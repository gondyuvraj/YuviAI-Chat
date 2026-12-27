namespace YuviAI.Application.DTOs.Messages;

public sealed record AttachmentSummaryDto(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    string Kind,
    long SizeBytes);

public sealed record MessageDto(
    Guid Id,
    Guid ConversationId,
    string Role,
    string Content,
    int TokenCount,
    string? Model,
    string Status,
    bool? MyFeedback,
    IReadOnlyList<AttachmentSummaryDto> Attachments,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
