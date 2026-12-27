namespace YuviAI.Application.Abstractions;

using Microsoft.EntityFrameworkCore;
using YuviAI.Domain.Entities;

public interface IAppDbContext
{
    DbSet<ApplicationUser> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<Message> Messages { get; }
    DbSet<Attachment> Attachments { get; }
    DbSet<MessageFeedback> MessageFeedbacks { get; }
    DbSet<UsageLog> UsageLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
