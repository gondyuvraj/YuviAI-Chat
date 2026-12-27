using YuviAI.Application.Common;
using YuviAI.Domain.Enums;
using YuviAI.Infrastructure.AI;

namespace YuviAI.Tests.Unit;

public sealed class AiUnitTests
{
    [Fact]
    public void ContextWindowBuilder_TrimsOldestMessages_AndKeepsLatestAndCustomInstructions()
    {
        var builder = new ContextWindowBuilder();
        var history = new List<AiMessageInput>
        {
            new(MessageRole.User, new string('A', 800)),
            new(MessageRole.Assistant, new string('B', 800)),
            new(MessageRole.User, "Final short question")
        };

        // Budget big enough for system prompt + final message, too small for all 3
        var request = builder.BuildRequest("Be concise and use bullet points.", history, maxContextTokens: 350);

        Assert.Contains("Be concise and use bullet points.", request.SystemPrompt);
        Assert.Equal("Final short question", request.Messages.Last().Content);
        Assert.True(request.Messages.Count < history.Count);
    }

    [Fact]
    public async Task MockAiProvider_StreamsChunksAndGeneratesTitle()
    {
        var provider = new MockAiProvider();
        var title = await provider.GenerateTitleAsync("How does JWT refresh token rotation work in ASP.NET Core?");
        Assert.False(string.IsNullOrWhiteSpace(title));
        Assert.True(title.Length <= 50);

        var chunks = new List<AiStreamChunk>();
        await foreach (var chunk in provider.StreamResponseAsync(
            new AiRequest("System", [new AiMessageInput(MessageRole.User, "Show me a C# example")])))
        {
            chunks.Add(chunk);
        }

        var fullText = string.Concat(chunks.Select(c => c.TextDelta));
        Assert.Contains("```csharp", fullText);
        Assert.True(chunks.Last().IsFinal);
        Assert.True(chunks.Last().TotalTokens > 0);
    }
}
