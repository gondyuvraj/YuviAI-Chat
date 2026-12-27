namespace YuviAI.Application.Common;

using YuviAI.Domain.Enums;

public sealed record AiMessageInput(
    MessageRole Role,
    string Content,
    IReadOnlyList<AiAttachmentInput>? Attachments = null);

public sealed record AiAttachmentInput(
    string FileName,
    string ContentType,
    AttachmentKind Kind,
    string? ExtractedText,
    byte[]? InlineData);

public sealed record AiRequest(
    string? SystemPrompt,
    IReadOnlyList<AiMessageInput> Messages,
    double Temperature = 0.7,
    int MaxOutputTokens = 2048);

public sealed record AiStreamChunk(
    string TextDelta,
    bool IsFinal = false,
    int? PromptTokens = null,
    int? CompletionTokens = null,
    int? TotalTokens = null,
    string? FinishReason = null);
