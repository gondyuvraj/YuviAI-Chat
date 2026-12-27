using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using YuviAI.Application.DTOs.Admin;
using YuviAI.Application.DTOs.Auth;
using YuviAI.Application.DTOs.Conversations;
using YuviAI.Application.DTOs.Feedback;
using YuviAI.Application.DTOs.Messages;

namespace YuviAI.Tests.Integration;

public sealed class AdvancedEndpointsTests : IClassFixture<YuviAiWebAppFactory>
{
    private readonly YuviAiWebAppFactory _factory;

    public AdvancedEndpointsTests(YuviAiWebAppFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateUserClientAsync(string name)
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

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest("admin@yuviai.test", "AdminPass1!"));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    [Fact]
    public async Task Attachments_ValidatesTypeAndMagicBytes_AndLinksToMessage()
    {
        var client = await CreateUserClientAsync("uploader");

        // 1. Disallowed extension (.exe) -> 400
        using (var exeForm = new MultipartFormDataContent())
        {
            var exeBytes = new ByteArrayContent([0x4D, 0x5A, 0x90, 0x00]);
            exeForm.Add(exeBytes, "file", "malware.exe");
            var res = await client.PostAsync("/api/v1/attachments", exeForm);
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }

        // 2. Spoofed PDF (wrong magic bytes) -> 400
        using (var fakePdfForm = new MultipartFormDataContent())
        {
            var fakePdfBytes = new ByteArrayContent(Encoding.UTF8.GetBytes("not really a pdf"));
            fakePdfForm.Add(fakePdfBytes, "file", "fake.pdf");
            var res = await client.PostAsync("/api/v1/attachments", fakePdfForm);
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }

        // 3. Valid TXT file -> 201 Created
        AttachmentSummaryDto? uploaded;
        using (var txtForm = new MultipartFormDataContent())
        {
            var txtBytes = new ByteArrayContent(Encoding.UTF8.GetBytes("YuviAI attachment notes: Clean Architecture keeps Domain pure."));
            txtForm.Add(txtBytes, "file", "notes.txt");
            var res = await client.PostAsync("/api/v1/attachments", txtForm);
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
            uploaded = await res.Content.ReadFromJsonAsync<AttachmentSummaryDto>();
        }

        Assert.NotNull(uploaded);
        Assert.Equal("text", uploaded.Kind);

        // 4. Send message with attachmentId and verify linked
        var conv = await (await client.PostAsJsonAsync("/api/v1/conversations", new CreateConversationRequest("File QA")))
            .Content.ReadFromJsonAsync<ConversationSummaryDto>();

        var sendRes = await client.PostAsJsonAsync(
            $"/api/v1/conversations/{conv!.Id}/messages",
            new SendMessageRequest("Summarize this file", [uploaded.Id]));
        Assert.Equal(HttpStatusCode.OK, sendRes.StatusCode);
        _ = await sendRes.Content.ReadAsStringAsync();

        var messages = await client.GetFromJsonAsync<IReadOnlyList<MessageDto>>($"/api/v1/conversations/{conv.Id}/messages");
        Assert.Single(messages![0].Attachments);
        Assert.Equal("notes.txt", messages[0].Attachments[0].OriginalFileName);
    }

    [Fact]
    public async Task Feedback_And_AdminStats_RoleProtection_Work()
    {
        var userA = await CreateUserClientAsync("rater");
        var userB = await CreateUserClientAsync("otheruser");
        var admin = await CreateAdminClientAsync();

        // Regular user gets 403 on /admin/stats
        Assert.Equal(HttpStatusCode.Forbidden, (await userA.GetAsync("/api/v1/admin/stats")).StatusCode);

        // Create chat & send message
        var conv = await (await userA.PostAsJsonAsync("/api/v1/conversations", new CreateConversationRequest("Rated Chat")))
            .Content.ReadFromJsonAsync<ConversationSummaryDto>();
        var sendRes = await userA.PostAsJsonAsync($"/api/v1/conversations/{conv!.Id}/messages", new SendMessageRequest("Hi YuviAI"));
        _ = await sendRes.Content.ReadAsStringAsync();

        var messages = await userA.GetFromJsonAsync<IReadOnlyList<MessageDto>>($"/api/v1/conversations/{conv.Id}/messages");
        var assistantMsg = messages!.First(m => m.Role == "assistant");

        // User B cannot rate User A's message -> 404
        var intrudeFb = await userB.PutAsJsonAsync($"/api/v1/messages/{assistantMsg.Id}/feedback", new MessageFeedbackRequest(true));
        Assert.Equal(HttpStatusCode.NotFound, intrudeFb.StatusCode);

        // User A likes -> updates to dislike -> verifies -> deletes
        var likeRes = await userA.PutAsJsonAsync($"/api/v1/messages/{assistantMsg.Id}/feedback", new MessageFeedbackRequest(true));
        Assert.Equal(HttpStatusCode.OK, likeRes.StatusCode);

        var dislikeRes = await userA.PutAsJsonAsync($"/api/v1/messages/{assistantMsg.Id}/feedback", new MessageFeedbackRequest(false));
        Assert.Equal(HttpStatusCode.OK, dislikeRes.StatusCode);

        var afterDislike = await userA.GetFromJsonAsync<IReadOnlyList<MessageDto>>($"/api/v1/conversations/{conv.Id}/messages");
        Assert.False(afterDislike!.First(m => m.Id == assistantMsg.Id).MyFeedback);

        var delFb = await userA.DeleteAsync($"/api/v1/messages/{assistantMsg.Id}/feedback");
        Assert.Equal(HttpStatusCode.NoContent, delFb.StatusCode);

        // Admin gets 200 with aggregate stats
        var statsRes = await admin.GetAsync("/api/v1/admin/stats");
        Assert.Equal(HttpStatusCode.OK, statsRes.StatusCode);
        var stats = await statsRes.Content.ReadFromJsonAsync<AdminStatsDto>();
        Assert.NotNull(stats);
        Assert.True(stats.TotalUsers >= 3);
        Assert.True(stats.TotalMessages >= 2);
        Assert.True(stats.TotalTokensUsed > 0);
        Assert.Equal(7, stats.Last7DaysUsage.Count);
    }
}
