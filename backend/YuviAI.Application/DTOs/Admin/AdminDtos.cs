namespace YuviAI.Application.DTOs.Admin;

public sealed record ProviderUsageDto(
    string Provider,
    string Model,
    int RequestCount,
    long TotalTokens);

public sealed record DailyUsageDto(
    string Date,
    int RequestCount,
    long TotalTokens);

public sealed record RecentUserSummaryDto(
    Guid Id,
    string DisplayName,
    string Email,
    int ConversationCount,
    int MessageCount,
    long TotalTokens,
    DateTimeOffset CreatedAt);

public sealed record AdminStatsDto(
    int TotalUsers,
    int TotalConversations,
    int TotalMessages,
    int TotalAiRequests,
    long TotalTokensUsed,
    int PositiveFeedbackCount,
    int NegativeFeedbackCount,
    IReadOnlyList<ProviderUsageDto> UsageByModel,
    IReadOnlyList<DailyUsageDto> Last7DaysUsage,
    IReadOnlyList<RecentUserSummaryDto> RecentUsers);
