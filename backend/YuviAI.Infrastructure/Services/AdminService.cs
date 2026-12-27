using Microsoft.EntityFrameworkCore;
using YuviAI.Application.Abstractions;
using YuviAI.Application.DTOs.Admin;

namespace YuviAI.Infrastructure.Services;

public sealed class AdminService(IAppDbContext dbContext) : IAdminService
{
    public async Task<AdminStatsDto> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var totalUsers = await dbContext.Users.AsNoTracking().CountAsync(cancellationToken);
        var totalConversations = await dbContext.Conversations.AsNoTracking().IgnoreQueryFilters().CountAsync(cancellationToken);
        var totalMessages = await dbContext.Messages.AsNoTracking().IgnoreQueryFilters().CountAsync(cancellationToken);

        var usageLogs = await dbContext.UsageLogs
            .AsNoTracking()
            .Select(u => new
            {
                u.Provider,
                u.Model,
                u.TotalTokens,
                u.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var totalAiRequests = usageLogs.Count;
        var totalTokensUsed = usageLogs.Sum(u => (long)u.TotalTokens);

        var positiveFeedbackCount = await dbContext.MessageFeedbacks
            .AsNoTracking()
            .CountAsync(f => f.IsPositive, cancellationToken);

        var negativeFeedbackCount = await dbContext.MessageFeedbacks
            .AsNoTracking()
            .CountAsync(f => !f.IsPositive, cancellationToken);

        var usageByModel = usageLogs
            .GroupBy(u => new { u.Provider, u.Model })
            .Select(g => new ProviderUsageDto(
                g.Key.Provider,
                g.Key.Model,
                g.Count(),
                g.Sum(x => (long)x.TotalTokens)))
            .OrderByDescending(x => x.TotalTokens)
            .ToList();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var last7Days = Enumerable.Range(0, 7)
            .Select(offset => today.AddDays(-6 + offset))
            .Select(day =>
            {
                var dayLogs = usageLogs.Where(u => DateOnly.FromDateTime(u.CreatedAt.UtcDateTime) == day).ToList();
                return new DailyUsageDto(
                    day.ToString("yyyy-MM-dd"),
                    dayLogs.Count,
                    dayLogs.Sum(x => (long)x.TotalTokens));
            })
            .ToList();

        var recentUsers = await dbContext.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .Take(10)
            .Select(u => new
            {
                u.Id,
                u.DisplayName,
                Email = u.Email ?? string.Empty,
                ConversationCount = u.Conversations.Count,
                MessageCount = u.Conversations.SelectMany(c => c.Messages).Count(),
                TotalTokens = u.UsageLogs.Sum(l => (long?)l.TotalTokens) ?? 0L,
                u.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new AdminStatsDto(
            totalUsers,
            totalConversations,
            totalMessages,
            totalAiRequests,
            totalTokensUsed,
            positiveFeedbackCount,
            negativeFeedbackCount,
            usageByModel,
            last7Days,
            recentUsers.Select(u => new RecentUserSummaryDto(
                u.Id,
                u.DisplayName,
                u.Email,
                u.ConversationCount,
                u.MessageCount,
                u.TotalTokens,
                u.CreatedAt)).ToList());
    }
}
