using YuviAI.Domain.Common;

namespace YuviAI.Domain.Entities;

public sealed class MessageFeedback : BaseEntity
{
    public Guid MessageId { get; set; }
    public Guid UserId { get; set; }
    public bool IsPositive { get; set; }

    public Message Message { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
