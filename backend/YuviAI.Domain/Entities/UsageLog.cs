using YuviAI.Domain.Common;

namespace YuviAI.Domain.Entities;

public sealed class UsageLog : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid? MessageId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens { get; set; }
    public int LatencyMs { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public Conversation? Conversation { get; set; }
    public Message? Message { get; set; }
}
