using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using YuviAI.Application.DTOs.Auth;
using YuviAI.Application.DTOs.Conversations;
using YuviAI.Application.DTOs.Messages;
using YuviAI.Infrastructure.Persistence;

namespace YuviAI.Tests.Integration;

public sealed class StreamingEndpointsTests : IClassFixture<YuviAiWebAppFactory>
{
    private readonly YuviAiWebAppFactory _factory;

    public StreamingEndpointsTests(YuviAiWebAppFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAuthedClientAsync(string name)
    {
        var client = _factory.CreateClient();
        var email = $"{name}-{Guid.NewGuid():N}@yuviai.test";
        var res = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", name));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    private static List<(string Event, JsonElement Data)> ParseSse(string raw)
    {
        var events = new List<(string, JsonElement)>();
        var blocks = raw.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (var block in blocks)
        {
            string? eventName = null;
            string? dataLine = null;
            foreach (var line in block.Split('\n'))
            {
                if (line.StartsWith("event: ", StringComparison.Ordinal)) eventName = line[7..];
                if (line.StartsWith("data: ", StringComparison.Ordinal)) dataLine = line[6..];
            }

            if (eventName is not null && dataLine is not null)
            {
                events.Add((eventName, JsonDocument.Parse(dataLine).RootElement.Clone()));
            }
        }

        return events;
    }

    [Fact]
    public async Task Send_AutoTitle_Regenerate_EditLast_And_UsageLog_Flow()
    {
        var userA = await CreateAuthedClientAsync("streamer");
        var userB = await CreateAuthedClientAsync("intruder");

        // 1. Create empty conversation ("New Chat")
        var convRes = await userA.PostAsJsonAsync("/api/v1/conversations", new CreateConversationRequest());
        var conv = await convRes.Content.ReadFromJsonAsync<ConversationSummaryDto>();
        Assert.Equal("New Chat", conv!.Title);

        // 2. Ownership check: User B gets 404 when trying to send into User A's chat
        var intrudeRes = await userB.PostAsJsonAsync(
            $"/api/v1/conversations/{conv.Id}/messages",
            new SendMessageRequest("Sneaky message"));
        Assert.Equal(HttpStatusCode.NotFound, intrudeRes.StatusCode);

        // 3. Send first message -> SSE streams meta, deltas, done + auto-generates title
        var sendRes = await userA.PostAsJsonAsync(
            $"/api/v1/conversations/{conv.Id}/messages",
            new SendMessageRequest("Explain dependency injection in ASP.NET Core"));
        Assert.Equal(HttpStatusCode.OK, sendRes.StatusCode);
        Assert.Equal("text/event-stream", sendRes.Content.Headers.ContentType?.MediaType);

        var sendEvents = ParseSse(await sendRes.Content.ReadAsStringAsync());
        Assert.Contains(sendEvents, e => e.Event == "meta");
        Assert.Contains(sendEvents, e => e.Event == "delta");
        Assert.Contains(sendEvents, e => e.Event == "done");

        var userMessageId = sendEvents.First(e => e.Event == "meta").Data.GetProperty("userMessageId").GetGuid();
        var updatedConv = await userA.GetFromJsonAsync<ConversationSummaryDto>($"/api/v1/conversations/{conv.Id}");
        Assert.NotEqual("New Chat", updatedConv!.Title);

        // 4. Regenerate replaces last assistant reply
        var regenRes = await userA.PostAsync($"/api/v1/conversations/{conv.Id}/messages/regenerate", null);
        Assert.Equal(HttpStatusCode.OK, regenRes.StatusCode);
        var regenEvents = ParseSse(await regenRes.Content.ReadAsStringAsync());
        Assert.Contains(regenEvents, e => e.Event == "done");

        var messagesAfterRegen = await userA.GetFromJsonAsync<IReadOnlyList<MessageDto>>(
            $"/api/v1/conversations/{conv.Id}/messages");
        Assert.Equal(2, messagesAfterRegen!.Count);

        // 5. Edit last user message updates content and re-streams fresh reply
        var editRes = await userA.PutAsJsonAsync(
            $"/api/v1/conversations/{conv.Id}/messages/{userMessageId}",
            new EditLastMessageRequest("Show me a C# example of dependency injection"));
        Assert.Equal(HttpStatusCode.OK, editRes.StatusCode);
        var editEvents = ParseSse(await editRes.Content.ReadAsStringAsync());
        Assert.Contains(editEvents, e => e.Event == "done");

        var messagesAfterEdit = await userA.GetFromJsonAsync<IReadOnlyList<MessageDto>>(
            $"/api/v1/conversations/{conv.Id}/messages");
        Assert.Equal(2, messagesAfterEdit!.Count);
        Assert.Equal("Show me a C# example of dependency injection", messagesAfterEdit[0].Content);
        Assert.Contains("```csharp", messagesAfterEdit[1].Content);

        // 6. Verify UsageLogs were recorded
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var usageCount = db.UsageLogs.Count(u => u.ConversationId == conv.Id);
        Assert.Equal(3, usageCount);
    }

    [Fact]
    public async Task PublicGuestChat_StreamsWithoutAuthentication()
    {
        var anonymousClient = _factory.CreateClient();
        var res = await anonymousClient.PostAsJsonAsync(
            "/api/v1/public/chat",
            new PublicChatRequest("Hello without logging in!"));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("text/event-stream", res.Content.Headers.ContentType?.MediaType);

        var events = ParseSse(await res.Content.ReadAsStringAsync());
        Assert.Contains(events, e => e.Event == "meta");
        Assert.Contains(events, e => e.Event == "delta");
        Assert.Contains(events, e => e.Event == "done");
    }
}
