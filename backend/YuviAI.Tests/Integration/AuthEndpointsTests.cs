using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using YuviAI.Api.Controllers.V1;
using YuviAI.Api.Middleware;
using YuviAI.Application.DTOs.Auth;
using YuviAI.Application.DTOs.Users;

namespace YuviAI.Tests.Integration;

public sealed class AuthEndpointsTests : IClassFixture<YuviAiWebAppFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointsTests(YuviAiWebAppFactory factory)
    {
        _client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });
    }

    [Fact]
    public async Task Register_Login_Refresh_ReuseDetection_And_PasswordChange_Flow()
    {
        var email = $"flow-{Guid.NewGuid():N}@yuviai.test";

        // 1. Register
        var regRes = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Flow User"));
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);

        var regBody = await regRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(regBody);
        Assert.False(string.IsNullOrWhiteSpace(regBody.AccessToken));

        var refreshCookie1 = ExtractCookie(regRes, AuthController.RefreshCookieName);
        var csrfCookie1 = ExtractCookie(regRes, CsrfProtectionMiddleware.CsrfCookieName);
        Assert.False(string.IsNullOrEmpty(refreshCookie1));
        Assert.False(string.IsNullOrEmpty(csrfCookie1));

        // Verify refresh cookie flags (HttpOnly; Secure; SameSite=Strict)
        var rawSetCookie = regRes.Headers.GetValues("Set-Cookie")
            .First(v => v.StartsWith(AuthController.RefreshCookieName + "=", StringComparison.Ordinal));
        Assert.Contains("httponly", rawSetCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", rawSetCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", rawSetCookie, StringComparison.OrdinalIgnoreCase);

        // 2. Duplicate register -> 409 Conflict
        var dupRes = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Flow User"));
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);

        // 3. Protected endpoint without token -> 401
        var unauthRes = await _client.GetAsync("/api/v1/users/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);

        // 4. Protected endpoint with token -> 200 & PATCH updates custom instructions
        var meReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users/me");
        meReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", regBody.AccessToken);
        var meRes = await _client.SendAsync(meReq);
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);

        var patchReq = new HttpRequestMessage(HttpMethod.Patch, "/api/v1/users/me")
        {
            Content = JsonContent.Create(new UpdateProfileRequest("Updated Name", "Explain simply with C# examples."))
        };
        patchReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", regBody.AccessToken);
        var patchRes = await _client.SendAsync(patchReq);
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);
        var patchedUser = await patchRes.Content.ReadFromJsonAsync<UserSummaryDto>();
        Assert.Equal("Updated Name", patchedUser?.DisplayName);
        Assert.Equal("Explain simply with C# examples.", patchedUser?.CustomInstructions);

        // 5. Refresh without CSRF header -> 403 Forbidden
        var noCsrfRefresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        noCsrfRefresh.Headers.Add("Cookie", $"{AuthController.RefreshCookieName}={refreshCookie1}; {CsrfProtectionMiddleware.CsrfCookieName}={csrfCookie1}");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(noCsrfRefresh)).StatusCode);

        // 6. Refresh with disallowed Origin -> 403 Forbidden
        var badOriginRefresh = CreateCookieRequest(HttpMethod.Post, "/api/v1/auth/refresh", refreshCookie1, csrfCookie1);
        badOriginRefresh.Headers.Add("Origin", "https://evil.example.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await _client.SendAsync(badOriginRefresh)).StatusCode);

        // 7. Valid refresh rotates token
        var okRefreshReq = CreateCookieRequest(HttpMethod.Post, "/api/v1/auth/refresh", refreshCookie1, csrfCookie1);
        okRefreshReq.Headers.Add("Origin", YuviAiWebAppFactory.AllowedOrigin);
        var okRefreshRes = await _client.SendAsync(okRefreshReq);
        Assert.Equal(HttpStatusCode.OK, okRefreshRes.StatusCode);

        var refreshCookie2 = ExtractCookie(okRefreshRes, AuthController.RefreshCookieName);
        var csrfCookie2 = ExtractCookie(okRefreshRes, CsrfProtectionMiddleware.CsrfCookieName);
        Assert.NotEqual(refreshCookie1, refreshCookie2);

        // 8. Replay old rotated token -> 401 AND revokes token 2 too!
        var replayReq = CreateCookieRequest(HttpMethod.Post, "/api/v1/auth/refresh", refreshCookie1, csrfCookie2);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(replayReq)).StatusCode);

        var token2AfterReuse = CreateCookieRequest(HttpMethod.Post, "/api/v1/auth/refresh", refreshCookie2, csrfCookie2);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(token2AfterReuse)).StatusCode);

        // 9. Login with wrong password -> 401; correct password -> 200
        var badLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "WrongPass1"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

        var goodLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "StrongPass1"));
        Assert.Equal(HttpStatusCode.OK, goodLogin.StatusCode);
        var loginBody = await goodLogin.Content.ReadFromJsonAsync<AuthResponse>();
        var loginRefresh = ExtractCookie(goodLogin, AuthController.RefreshCookieName);
        var loginCsrf = ExtractCookie(goodLogin, CsrfProtectionMiddleware.CsrfCookieName);

        // 10. Change password revokes active refresh token
        var pwReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/users/me/password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest("StrongPass1", "NewStrongPass2"))
        };
        pwReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginBody!.AccessToken);
        var pwRes = await _client.SendAsync(pwReq);
        Assert.Equal(HttpStatusCode.NoContent, pwRes.StatusCode);

        var refreshAfterPw = CreateCookieRequest(HttpMethod.Post, "/api/v1/auth/refresh", loginRefresh, loginCsrf);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(refreshAfterPw)).StatusCode);
    }

    private static HttpRequestMessage CreateCookieRequest(HttpMethod method, string path, string refresh, string csrf)
    {
        var req = new HttpRequestMessage(method, path);
        req.Headers.Add("Cookie", $"{AuthController.RefreshCookieName}={refresh}; {CsrfProtectionMiddleware.CsrfCookieName}={csrf}");
        req.Headers.Add(CsrfProtectionMiddleware.CsrfHeaderName, csrf);
        return req;
    }

    private static string ExtractCookie(HttpResponseMessage response, string name)
    {
        var header = response.Headers.GetValues("Set-Cookie")
            .FirstOrDefault(v => v.StartsWith(name + "=", StringComparison.Ordinal));
        if (header is null)
        {
            return string.Empty;
        }

        var firstPart = header.Split(';', 2)[0];
        return firstPart[(name.Length + 1)..];
    }
}
