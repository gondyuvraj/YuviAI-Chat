using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using YuviAI.Application.Common;
using YuviAI.Application.DTOs.Auth;
using YuviAI.Application.DTOs.Conversations;
using YuviAI.Application.DTOs.Messages;

namespace YuviAI.Tests.Integration;

public sealed class ConversationEndpointsTests : IClassFixture<YuviAiWebAppFactory>
{
    private readonly YuviAiWebAppFactory _factory;

    public ConversationEndpointsTests(YuviAiWebAppFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string label)
    {
        var client = _factory.CreateClient();
        var email = $"{label}-{Guid.NewGuid():N}@yuviai.test";
        var res = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", label));
        res.EnsureSuccessStatusCode();

        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    [Fact]
    public async Task Unauthenticated_Request_Returns401()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/conversations");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Conversations_Crud_PinOrdering_Search_Paging_And_SoftDelete()
    {
        var client = await CreateAuthenticatedClientAsync("alice");

        // Create two conversations
        var firstRes = await client.PostAsJsonAsync("/api/v1/conversations", new CreateConversationRequest("Learning EF Core"));
        Assert.Equal(HttpStatusCode.Created, firstRes.StatusCode);
        var first = await firstRes.Content.ReadFromJsonAsync<ConversationSummaryDto>();

        await Task.Delay(20);
        var secondRes = await client.PostAsJsonAsync("/api/v1/conversations", new CreateConversationRequest("React CSS Modules"));
        var second = await secondRes.Content.ReadFromJsonAsync<ConversationSummaryDto>();

        // Default list: newest first
        var list1 = await client.GetFromJsonAsync<PagedResult<ConversationSummaryDto>>("/api/v1/conversations?page=1&pageSize=10");
        Assert.NotNull(list1);
        Assert.Equal(2, list1.TotalCount);
        Assert.Equal(second!.Id, list1.Items[0].Id);

        // Pin & rename the first -> should jump to the top
        var patchRes = await client.PatchAsJsonAsync($"/api/v1/conversations/{first!.Id}",
            new UpdateConversationRequest("EF Core Mastery", IsPinned: true));
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);
        var updated = await patchRes.Content.ReadFromJsonAsync<ConversationSummaryDto>();
        Assert.True(updated!.IsPinned);
        Assert.Equal("EF Core Mastery", updated.Title);

        var listPinned = await client.GetFromJsonAsync<PagedResult<ConversationSummaryDto>>("/api/v1/conversations");
        Assert.Equal(first.Id, listPinned!.Items[0].Id);

        // Search
        var search = await client.GetFromJsonAsync<PagedResult<ConversationSummaryDto>>("/api/v1/conversations?search=mastery");
        Assert.Single(search!.Items);
        Assert.Equal(first.Id, search.Items[0].Id);

        // Paging
        var paged = await client.GetFromJsonAsync<PagedResult<ConversationSummaryDto>>("/api/v1/conversations?page=1&pageSize=1");
        Assert.Single(paged!.Items);
        Assert.Equal(2, paged.TotalCount);
        Assert.True(paged.HasNextPage);

        // Validation failure on empty update & invalid pageSize
        var emptyPatch = await client.PatchAsJsonAsync($"/api/v1/conversations/{first.Id}", new UpdateConversationRequest());
        Assert.Equal(HttpStatusCode.BadRequest, emptyPatch.StatusCode);
        var badPage = await client.GetAsync("/api/v1/conversations?pageSize=500");
        Assert.Equal(HttpStatusCode.BadRequest, badPage.StatusCode);

        // Messages list starts empty
        var messages = await client.GetFromJsonAsync<IReadOnlyList<MessageDto>>($"/api/v1/conversations/{first.Id}/messages");
        Assert.Empty(messages!);

        // Soft delete hides conversation from GET and list
        var delRes = await client.DeleteAsync($"/api/v1/conversations/{first.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/conversations/{first.Id}")).StatusCode);

        var listAfterDelete = await client.GetFromJsonAsync<PagedResult<ConversationSummaryDto>>("/api/v1/conversations");
        Assert.Single(listAfterDelete!.Items);
        Assert.Equal(second.Id, listAfterDelete.Items[0].Id);
    }

    [Fact]
    public async Task OwnershipIsolation_UserBCannotAccessUserAConversation()
    {
        var userA = await CreateAuthenticatedClientAsync("owner");
        var userB = await CreateAuthenticatedClientAsync("other");

        var createRes = await userA.PostAsJsonAsync("/api/v1/conversations", new CreateConversationRequest("Private Notes"));
        var privateChat = await createRes.Content.ReadFromJsonAsync<ConversationSummaryDto>();

        // User B list must not include User A's chat
        var listB = await userB.GetFromJsonAsync<PagedResult<ConversationSummaryDto>>("/api/v1/conversations");
        Assert.Empty(listB!.Items);

        // Every direct access attempt by User B returns 404 (prevents ID enumeration)
        Assert.Equal(HttpStatusCode.NotFound, (await userB.GetAsync($"/api/v1/conversations/{privateChat!.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.PatchAsJsonAsync($"/api/v1/conversations/{privateChat.Id}", new UpdateConversationRequest("Hacked"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.DeleteAsync($"/api/v1/conversations/{privateChat.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.GetAsync($"/api/v1/conversations/{privateChat.Id}/messages")).StatusCode);
    }
}
