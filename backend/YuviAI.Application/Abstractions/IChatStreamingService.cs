namespace YuviAI.Application.Abstractions;

using YuviAI.Application.DTOs.Messages;

public interface IChatStreamingService
{
    IAsyncEnumerable<SseEventPayload> SendMessageStreamAsync(
        Guid conversationId,
        SendMessageRequest request,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<SseEventPayload> RegenerateLastReplyStreamAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<SseEventPayload> EditLastUserMessageStreamAsync(
        Guid conversationId,
        Guid messageId,
        EditLastMessageRequest request,
        CancellationToken cancellationToken = default);
}
