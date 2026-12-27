using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;

namespace YuviAI.Infrastructure.AI;

public sealed class ContextWindowBuilder : IContextWindowBuilder
{
    private const string BaseSystemPrompt =
        "You are YuviAI, a helpful, accurate, and clear AI assistant. " +
        "Format answers cleanly using Markdown when appropriate, and keep explanations easy to follow.";

    private const int MessageOverheadTokens = 6;

    public int EstimateTokens(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        // Standard rough heuristic: ~4 characters per token for English/code
        return Math.Max(1, (int)Math.Ceiling(text.Length / 4.0));
    }

    public AiRequest BuildRequest(
        string? customInstructions,
        IReadOnlyList<AiMessageInput> history,
        int maxContextTokens)
    {
        var systemPrompt = string.IsNullOrWhiteSpace(customInstructions)
            ? BaseSystemPrompt
            : $"{BaseSystemPrompt}\n\nUser custom instructions:\n{customInstructions.Trim()}";

        var budget = Math.Max(256, maxContextTokens - EstimateTokens(systemPrompt));
        var selected = new List<AiMessageInput>();
        var usedTokens = 0;

        // Walk newest -> oldest so recent context is always preserved
        for (var i = history.Count - 1; i >= 0; i--)
        {
            var msg = history[i];
            var msgTokens = EstimateTokens(msg.Content) + MessageOverheadTokens;

            if (msg.Attachments is not null)
            {
                foreach (var attachment in msg.Attachments)
                {
                    if (!string.IsNullOrEmpty(attachment.ExtractedText))
                    {
                        msgTokens += EstimateTokens(attachment.ExtractedText);
                    }
                    else if (attachment.InlineData is not null)
                    {
                        msgTokens += 258; // Typical inline image token allowance
                    }
                }
            }

            // Always include the most recent message even if it alone exceeds the budget
            if (selected.Count > 0 && usedTokens + msgTokens > budget)
            {
                break;
            }

            selected.Add(msg);
            usedTokens += msgTokens;
        }

        selected.Reverse();
        return new AiRequest(systemPrompt, selected);
    }
}
