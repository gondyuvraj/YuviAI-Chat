namespace YuviAI.Application.Abstractions;

using YuviAI.Domain.Entities;

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(ApplicationUser user, IReadOnlyList<string> roles);
    string GenerateRefreshToken();
    string HashToken(string rawToken);
}
