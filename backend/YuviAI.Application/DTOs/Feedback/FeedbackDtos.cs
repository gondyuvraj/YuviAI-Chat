namespace YuviAI.Application.DTOs.Feedback;

public sealed record MessageFeedbackRequest(bool IsPositive);

public sealed record MessageFeedbackDto(
    Guid MessageId,
    bool IsPositive,
    DateTimeOffset UpdatedAt);
