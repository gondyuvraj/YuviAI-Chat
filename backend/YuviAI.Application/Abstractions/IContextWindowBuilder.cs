namespace YuviAI.Application.Abstractions;

using YuviAI.Application.Common;

public interface IContextWindowBuilder
{
    AiRequest BuildRequest(
        string? customInstructions,
        IReadOnlyList<AiMessageInput> history,
        int maxContextTokens);

    int EstimateTokens(string? text);
}
