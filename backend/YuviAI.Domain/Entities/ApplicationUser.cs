using Microsoft.AspNetCore.Identity;

namespace YuviAI.Domain.Entities;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
    public string? CustomInstructions { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
    public ICollection<Conversation> Conversations { get; set; } = [];
    public ICollection<Attachment> Attachments { get; set; } = [];
    public ICollection<MessageFeedback> MessageFeedbacks { get; set; } = [];
    public ICollection<UsageLog> UsageLogs { get; set; } = [];
}
