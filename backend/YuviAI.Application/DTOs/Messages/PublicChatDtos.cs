namespace YuviAI.Application.DTOs.Messages;

public sealed record PublicChatTurnDto(
    string Role,
    string Content);

public sealed record PublicChatRequest(
    string Message,
    IReadOnlyList<PublicChatTurnDto>? History = null);
