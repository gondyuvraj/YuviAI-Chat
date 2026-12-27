using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.Common.Options;
using YuviAI.Domain.Enums;

namespace YuviAI.Infrastructure.AI;

public sealed class GeminiProvider(
    HttpClient httpClient,
    IOptions<GeminiOptions> options,
    ILogger<GeminiProvider> logger) : IAiProvider
{
    private readonly GeminiOptions _options = options.Value;

    public string ProviderName => "gemini";
    public string ModelName => _options.Model;

    public async IAsyncEnumerable<AiStreamChunk> StreamResponseAsync(
        AiRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw AppException.ServiceUnavailable(
                "AI service is not configured yet. Please add a Gemini API key.",
                "ai_not_configured");
        }

        var url = $"{_options.BaseUrl.TrimEnd('/')}/models/{Uri.EscapeDataString(_options.Model)}:streamGenerateContent?alt=sse";
        var payload = BuildGeminiPayload(request);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        // Send API key via header instead of query string so it never appears in URL logs
        httpRequest.Headers.Add("x-goog-api-key", _options.ApiKey);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(10, _options.TimeoutSeconds)));

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Gemini request timed out after {TimeoutSeconds}s.", _options.TimeoutSeconds);
            throw AppException.ServiceUnavailable(
                "The AI took too long to respond. Please try again in a moment.",
                "ai_timeout");
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Network error calling Gemini API.");
            throw AppException.ServiceUnavailable(
                "Could not reach the AI service right now. Please try again shortly.",
                "ai_unreachable");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                await ThrowFriendlyGeminiErrorAsync(response, timeoutCts.Token);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(timeoutCts.Token);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            int? promptTokens = null;
            int? completionTokens = null;
            int? totalTokens = null;
            string? finishReason = null;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string? line;
                try
                {
                    line = await reader.ReadLineAsync(timeoutCts.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    throw AppException.ServiceUnavailable(
                        "The AI response timed out partway through. Please try regenerating.",
                        "ai_timeout");
                }

                if (line is null)
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:", StringComparison.Ordinal))
                {
                    continue;
                }

                var json = line["data:".Length..].Trim();
                if (string.IsNullOrEmpty(json) || json == "[DONE]")
                {
                    continue;
                }

                var parsed = ParseSseChunk(json);
                if (parsed.PromptTokens.HasValue) promptTokens = parsed.PromptTokens;
                if (parsed.CompletionTokens.HasValue) completionTokens = parsed.CompletionTokens;
                if (parsed.TotalTokens.HasValue) totalTokens = parsed.TotalTokens;
                if (!string.IsNullOrEmpty(parsed.FinishReason)) finishReason = parsed.FinishReason;

                if (!string.IsNullOrEmpty(parsed.TextDelta))
                {
                    yield return new AiStreamChunk(parsed.TextDelta);
                }
            }

            yield return new AiStreamChunk(
                TextDelta: string.Empty,
                IsFinal: true,
                PromptTokens: promptTokens,
                CompletionTokens: completionTokens,
                TotalTokens: totalTokens,
                FinishReason: finishReason);
        }
    }

    public Task<string> GenerateTitleAsync(
        string firstUserMessage,
        CancellationToken cancellationToken = default)
    {
        // Build titles locally so the first AI reply starts streaming immediately
        // without waiting on a second Gemini round-trip or burning free-tier quota.
        return Task.FromResult(FallbackTitle(firstUserMessage));
    }

    private static object BuildGeminiPayload(AiRequest request)
    {
        var contents = request.Messages.Select(m => new
        {
            role = m.Role == MessageRole.Assistant ? "model" : "user",
            parts = BuildParts(m)
        }).ToList();

        var body = new Dictionary<string, object>
        {
            ["contents"] = contents,
            ["generationConfig"] = new
            {
                temperature = request.Temperature,
                maxOutputTokens = request.MaxOutputTokens
            }
        };

        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
        {
            body["systemInstruction"] = new
            {
                parts = new[] { new { text = request.SystemPrompt } }
            };
        }

        return body;
    }

    private static List<object> BuildParts(AiMessageInput message)
    {
        var parts = new List<object>();

        if (message.Attachments is not null)
        {
            foreach (var attachment in message.Attachments)
            {
                if (attachment.Kind == AttachmentKind.Image && attachment.InlineData is { Length: > 0 })
                {
                    parts.Add(new
                    {
                        inlineData = new
                        {
                            mimeType = attachment.ContentType,
                            data = Convert.ToBase64String(attachment.InlineData)
                        }
                    });
                }
                else if (!string.IsNullOrWhiteSpace(attachment.ExtractedText))
                {
                    parts.Add(new
                    {
                        text = $"[Attached file: {attachment.FileName}]\n{attachment.ExtractedText}\n[End of attached file]"
                    });
                }
            }
        }

        parts.Add(new { text = message.Content });
        return parts;
    }

    private AiStreamChunk ParseSseChunk(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var textBuilder = new StringBuilder();
            string? finishReason = null;

            if (root.TryGetProperty("candidates", out var candidates) &&
                candidates.ValueKind == JsonValueKind.Array &&
                candidates.GetArrayLength() > 0)
            {
                var first = candidates[0];
                if (first.TryGetProperty("finishReason", out var reasonEl) && reasonEl.ValueKind == JsonValueKind.String)
                {
                    finishReason = reasonEl.GetString();
                }

                if (first.TryGetProperty("content", out var contentEl) &&
                    contentEl.TryGetProperty("parts", out var partsEl) &&
                    partsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var part in partsEl.EnumerateArray())
                    {
                        if (part.TryGetProperty("text", out var textEl) && textEl.ValueKind == JsonValueKind.String)
                        {
                            textBuilder.Append(textEl.GetString());
                        }
                    }
                }
            }

            int? promptTokens = null;
            int? completionTokens = null;
            int? totalTokens = null;

            if (root.TryGetProperty("usageMetadata", out var usage))
            {
                if (usage.TryGetProperty("promptTokenCount", out var p) && p.TryGetInt32(out var pv)) promptTokens = pv;
                if (usage.TryGetProperty("candidatesTokenCount", out var c) && c.TryGetInt32(out var cv)) completionTokens = cv;
                if (usage.TryGetProperty("totalTokenCount", out var t) && t.TryGetInt32(out var tv)) totalTokens = tv;
            }

            return new AiStreamChunk(
                TextDelta: textBuilder.ToString(),
                IsFinal: false,
                PromptTokens: promptTokens,
                CompletionTokens: completionTokens,
                TotalTokens: totalTokens,
                FinishReason: finishReason);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Skipping malformed Gemini SSE chunk.");
            return new AiStreamChunk(string.Empty);
        }
    }

    private async Task ThrowFriendlyGeminiErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var rawBody = await response.Content.ReadAsStringAsync(cancellationToken);
        logger.LogWarning("Gemini API returned {StatusCode}: {Body}", (int)response.StatusCode,
            rawBody.Length > 500 ? rawBody[..500] : rawBody);

        throw response.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => AppException.TooManyRequests(
                "AI quota or rate limit reached for this moment. Please wait a few seconds and try again.",
                "ai_quota_exceeded"),
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => AppException.ServiceUnavailable(
                "The configured Gemini API key was rejected. Please verify your API key settings.",
                "ai_auth_failed"),
            HttpStatusCode.NotFound => AppException.ServiceUnavailable(
                $"The configured Gemini model ('{_options.Model}') was not found. Check Gemini:Model in configuration.",
                "ai_model_not_found"),
            HttpStatusCode.BadRequest => AppException.BadRequest(
                "The AI could not process that request. Please try shortening or rephrasing your message.",
                "ai_bad_request"),
            _ => AppException.ServiceUnavailable(
                "The AI service encountered a temporary error. Please try again in a moment.",
                "ai_provider_error")
        };
    }

    private static string FallbackTitle(string message)
    {
        var words = message.ReplaceLineEndings(" ").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6);
        var title = string.Join(' ', words);
        if (title.Length > 50)
        {
            title = title[..47].TrimEnd() + "...";
        }

        return string.IsNullOrWhiteSpace(title) ? "New Chat" : title;
    }
}
