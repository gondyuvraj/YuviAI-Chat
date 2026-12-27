using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using YuviAI.Application.Common.Options;
using YuviAI.Application.DTOs.Auth;
using YuviAI.Application.Validators;
using YuviAI.Domain.Entities;
using YuviAI.Infrastructure.Identity;

namespace YuviAI.Tests.Unit;

public sealed class AuthUnitTests
{
    private static TokenService CreateTokenService() =>
        new(Options.Create(new JwtOptions
        {
            Issuer = "YuviAI.Api",
            Audience = "YuviAI.Client",
            SecretKey = "A_Very_Long_And_Secure_Test_Key_For_JWT_Signing_123456!",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        }));

    [Fact]
    public void CreateAccessToken_ContainsExpectedClaimsAndExpiry()
    {
        var service = CreateTokenService();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "yuvi@example.com",
            DisplayName = "Yuvi"
        };

        var (token, expiresAt) = service.CreateAccessToken(user, ["User", "Admin"]);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(user.Id.ToString(), parsed.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal("yuvi@example.com", parsed.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
        Assert.True(expiresAt > DateTimeOffset.UtcNow.AddMinutes(14));
    }

    [Fact]
    public void GenerateRefreshToken_IsUniqueAndHashesDeterministically()
    {
        var service = CreateTokenService();
        var first = service.GenerateRefreshToken();
        var second = service.GenerateRefreshToken();

        Assert.NotEqual(first, second);
        Assert.Equal(service.HashToken(first), service.HashToken(first));
        Assert.NotEqual(service.HashToken(first), service.HashToken(second));
        Assert.Equal(64, service.HashToken(first).Length); // SHA-256 hex length
    }

    [Theory]
    [InlineData("short1A", false)]
    [InlineData("alllowercase1", false)]
    [InlineData("ALLUPPERCASE1", false)]
    [InlineData("NoDigitsHere", false)]
    [InlineData("ValidPass1", true)]
    public void RegisterValidator_EnforcesPasswordRules(string password, bool shouldBeValid)
    {
        var validator = new RegisterRequestValidator();
        var result = validator.Validate(new RegisterRequest("user@example.com", password, "Yuvi"));
        Assert.Equal(shouldBeValid, result.IsValid);
    }
}
