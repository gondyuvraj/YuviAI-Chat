namespace YuviAI.Application.DTOs.Auth;

public sealed record RegisterRequest(
    string Email,
    string Password,
    string DisplayName);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string DisplayName,
    string? CustomInstructions,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt);

public sealed record AuthResponse(
    string AccessToken,
    int ExpiresInSeconds,
    UserSummaryDto User);

// Keeps refresh cookie details out of AuthResponse so controllers write the HttpOnly cookie.
public sealed record AuthSessionResult(
    AuthResponse Response,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

public sealed record CsrfTokenResponse(string Token);
