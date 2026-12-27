namespace YuviAI.Application.DTOs.Messages;

public sealed record SendMessageRequest(
    string Content,
    IReadOnlyList<Guid>? AttachmentIds = null);

public sealed record EditLastMessageRequest(
    string Content);

public sealed record SseEventPayload(
    string EventName,
    object Data);
