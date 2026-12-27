using YuviAI.Domain.Common;
using YuviAI.Domain.Enums;

namespace YuviAI.Domain.Entities;

public sealed class Message : BaseEntity
{
    public Guid ConversationId { get; set; }
    public MessageRole Role { get; set; }
    public string Content { get; set; } = string.Empty;
    public int TokenCount { get; set; }
    public string? Model { get; set; }
    public MessageStatus Status { get; set; } = MessageStatus.Completed;

    public Conversation Conversation { get; set; } = null!;
    public ICollection<Attachment> Attachments { get; set; } = [];
    public ICollection<MessageFeedback> Feedbacks { get; set; } = [];
    public ICollection<UsageLog> UsageLogs { get; set; } = [];
}
