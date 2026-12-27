using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YuviAI.Api.Configuration;
using YuviAI.Application.Abstractions;
using YuviAI.Application.DTOs.Messages;

namespace YuviAI.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/conversations/{conversationId:guid}/messages")]
[EnableRateLimiting(RateLimitPolicies.Ai)]
public sealed class MessagesController(
    IChatStreamingService chatStreamingService,
    IValidator<SendMessageRequest> sendValidator,
    IValidator<EditLastMessageRequest> editValidator) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [HttpPost]
    [Produces("text/event-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task Send(
        Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        await sendValidator.ValidateAndThrowAsync(request, cancellationToken);
        await WriteSseStreamAsync(
            chatStreamingService.SendMessageStreamAsync(conversationId, request, cancellationToken),
            cancellationToken);
    }

    [HttpPost("regenerate")]
    [Produces("text/event-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task Regenerate(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await WriteSseStreamAsync(
            chatStreamingService.RegenerateLastReplyStreamAsync(conversationId, cancellationToken),
            cancellationToken);
    }

    [HttpPut("{messageId:guid}")]
    [Produces("text/event-stream")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task EditLastMessage(
        Guid conversationId,
        Guid messageId,
        [FromBody] EditLastMessageRequest request,
        CancellationToken cancellationToken)
    {
        await editValidator.ValidateAndThrowAsync(request, cancellationToken);
        await WriteSseStreamAsync(
            chatStreamingService.EditLastUserMessageStreamAsync(conversationId, messageId, request, cancellationToken),
            cancellationToken);
    }

    private async Task WriteSseStreamAsync(
        IAsyncEnumerable<SseEventPayload> stream,
        CancellationToken cancellationToken)
    {
        var headersSent = false;

        await foreach (var evt in stream.WithCancellation(cancellationToken))
        {
            if (!headersSent)
            {
                Response.StatusCode = StatusCodes.Status200OK;
                Response.ContentType = "text/event-stream; charset=utf-8";
                Response.Headers.CacheControl = "no-cache";
                Response.Headers.Connection = "keep-alive";
                Response.Headers["X-Accel-Buffering"] = "no";
                headersSent = true;
            }

            var json = JsonSerializer.Serialize(evt.Data, JsonOptions);
            await Response.WriteAsync($"event: {evt.EventName}\ndata: {json}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
}
