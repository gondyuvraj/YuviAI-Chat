namespace YuviAI.Application.DTOs.Conversations;

public sealed record ConversationSummaryDto(
    Guid Id,
    string Title,
    bool IsPinned,
    int MessageCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ConversationQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null);

public sealed record CreateConversationRequest(
    string? Title = null);

public sealed record UpdateConversationRequest(
    string? Title = null,
    bool? IsPinned = null);
