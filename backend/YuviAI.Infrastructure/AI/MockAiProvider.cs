using System.Runtime.CompilerServices;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;

namespace YuviAI.Infrastructure.AI;

// Fallback provider so the app and tests work locally without a Gemini API key.
public sealed class MockAiProvider : IAiProvider
{
    public string ProviderName => "mock";
    public string ModelName => "mock-yuviai-1";

    public async IAsyncEnumerable<AiStreamChunk> StreamResponseAsync(
        AiRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var lastUserMessage = request.Messages.LastOrDefault()?.Content ?? "Hello";
        var promptTokens = request.Messages.Sum(m => Math.Max(1, m.Content.Length / 4));
        if (!string.IsNullOrWhiteSpace(request.SystemPrompt))
        {
            promptTokens += request.SystemPrompt.Length / 4;
        }

        var reply = BuildReply(lastUserMessage, request.SystemPrompt);
        var chunks = SplitIntoWordChunks(reply);
        var completionTokens = Math.Max(1, reply.Length / 4);

        foreach (var chunk in chunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(12, cancellationToken);
            yield return new AiStreamChunk(chunk);
        }

        yield return new AiStreamChunk(
            TextDelta: string.Empty,
            IsFinal: true,
            PromptTokens: promptTokens,
            CompletionTokens: completionTokens,
            TotalTokens: promptTokens + completionTokens,
            FinishReason: "STOP");
    }

    public Task<string> GenerateTitleAsync(
        string firstUserMessage,
        CancellationToken cancellationToken = default)
    {
        var cleaned = string.Join(' ',
            firstUserMessage
                .ReplaceLineEndings(" ")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(6));

        if (cleaned.Length > 50)
        {
            cleaned = cleaned[..47].TrimEnd() + "...";
        }

        return Task.FromResult(string.IsNullOrWhiteSpace(cleaned) ? "New Chat" : cleaned);
    }

    private static string BuildReply(string prompt, string? systemPrompt)
    {
        var lower = prompt.ToLowerInvariant();
        var hasCustomInstructions = systemPrompt?.Contains("User custom instructions:") == true;
        var note = hasCustomInstructions
            ? "\n\n*(Demo reply — custom instructions are active.)*"
            : "\n\n*(Demo reply — set `Gemini:ApiKey` in user-secrets to switch to live Gemini answers.)*";

        if (lower.Contains("code") || lower.Contains("c#") || lower.Contains("example") || lower.Contains("react"))
        {
            return $$"""
                Here is a simple example for **"{{Shorten(prompt)}}"**:

                ```csharp
                public sealed record Greeting(string Name, string App = "YuviAI Chat")
                {
                    public string Format() => $"Hello, {Name}! Welcome to {App}.";
                }
                ```

                - Records keep DTOs short and immutable.
                - Replies stream over Server-Sent Events (SSE).
                - Code blocks have syntax highlighting and a copy button.{{note}}
                """;
        }

        return $"""
            Got your question about **"{Shorten(prompt)}"**:

            1. This response is streaming live word by word.
            2. Recent messages stay in context so follow-ups make sense.
            3. You can ask for C# or React code, edit your last message, or click **Regenerate**.{note}
            """;
    }

    private static string Shorten(string text)
    {
        var trimmed = text.Trim().ReplaceLineEndings(" ");
        return trimmed.Length <= 60 ? trimmed : trimmed[..57] + "...";
    }

    private static IEnumerable<string> SplitIntoWordChunks(string text)
    {
        var start = 0;
        while (start < text.Length)
        {
            var nextSpace = text.IndexOf(' ', start);
            if (nextSpace == -1)
            {
                yield return text[start..];
                yield break;
            }

            yield return text[start..(nextSpace + 1)];
            start = nextSpace + 1;
        }
    }
}
