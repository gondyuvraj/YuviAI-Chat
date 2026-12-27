using YuviAI.Domain.Common;

namespace YuviAI.Domain.Entities;

public sealed class Conversation : BaseEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = "New Chat";
    public bool IsPinned { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ICollection<Message> Messages { get; set; } = [];
    public ICollection<Attachment> Attachments { get; set; } = [];
    public ICollection<UsageLog> UsageLogs { get; set; } = [];
}
