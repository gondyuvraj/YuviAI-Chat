using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YuviAI.Api.Configuration;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.DTOs.Messages;
using YuviAI.Domain.Enums;

namespace YuviAI.Api.Controllers.V1;

// Public guest chat — lets visitors try YuviAI without signing in (nothing is saved to DB).
[ApiController]
[AllowAnonymous]
[Route("api/v1/public")]
[EnableRateLimiting(RateLimitPolicies.GuestAi)]
public sealed class PublicChatController(
    IAiProvider aiProvider,
    IContextWindowBuilder contextWindowBuilder,
    IValidator<PublicChatRequest> validator,
    ILogger<PublicChatController> logger) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [HttpPost("chat")]
    [Produces("text/event-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task Chat(
        [FromBody] PublicChatRequest request,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var history = new List<AiMessageInput>();
        if (request.History is not null)
        {
            foreach (var turn in request.History)
            {
                var role = string.Equals(turn.Role, "assistant", StringComparison.OrdinalIgnoreCase)
                    ? MessageRole.Assistant
                    : MessageRole.User;
                history.Add(new AiMessageInput(role, turn.Content.Trim()));
            }
        }

        history.Add(new AiMessageInput(MessageRole.User, request.Message.Trim()));

        var aiRequest = contextWindowBuilder.BuildRequest(
            customInstructions: null,
            history: history,
            maxContextTokens: 3000);

        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no";

        await WriteEventAsync("meta", new
        {
            provider = aiProvider.ProviderName,
            model = aiProvider.ModelName,
            guest = true
        }, cancellationToken);

        await using var enumerator = aiProvider.StreamResponseAsync(aiRequest, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            AiStreamChunk chunk;
            try
            {
                if (!await enumerator.MoveNextAsync())
                {
                    break;
                }
                chunk = enumerator.Current;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (AppException ex)
            {
                await WriteEventAsync("error", new { code = ex.ErrorCode, message = ex.Message }, CancellationToken.None);
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error in guest chat stream.");
                await WriteEventAsync("error", new
                {
                    code = "guest_stream_failed",
                    message = "Unable to generate a response right now. Please try again."
                }, CancellationToken.None);
                return;
            }

            if (!string.IsNullOrEmpty(chunk.TextDelta))
            {
                await WriteEventAsync("delta", new { text = chunk.TextDelta }, cancellationToken);
            }
        }

        await WriteEventAsync("done", new { status = "completed", model = aiProvider.ModelName }, cancellationToken);
    }

    private async Task WriteEventAsync(string eventName, object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        await Response.WriteAsync($"event: {eventName}\ndata: {json}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
