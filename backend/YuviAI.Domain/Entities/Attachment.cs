using YuviAI.Domain.Common;
using YuviAI.Domain.Enums;

namespace YuviAI.Domain.Entities;

public sealed class Attachment : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid? MessageId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public AttachmentKind Kind { get; set; }
    public long SizeBytes { get; set; }
    public string? ExtractedText { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public Conversation? Conversation { get; set; }
    public Message? Message { get; set; }
}
