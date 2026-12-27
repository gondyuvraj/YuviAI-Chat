using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.Common.Options;
using YuviAI.Application.DTOs.Auth;
using YuviAI.Domain.Entities;
using YuviAI.Infrastructure.Persistence;

namespace YuviAI.Infrastructure.Identity;

public sealed class AuthService(
    UserManager<ApplicationUser> userManager,
    IAppDbContext dbContext,
    ITokenService tokenService,
    IOptions<JwtOptions> jwtOptions,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<AuthSessionResult> RegisterAsync(
        RegisterRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            throw AppException.Conflict("An account with this email already exists.", "email_in_use");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = request.DisplayName.Trim()
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var message = string.Join(" ", createResult.Errors.Select(e => e.Description));
            throw AppException.BadRequest(message, "identity_error");
        }

        await userManager.AddToRoleAsync(user, AppRoles.User);
        logger.LogInformation("New user registered: {UserId}", user.Id);

        return await IssueSessionAsync(user, ipAddress, replacedToken: null, cancellationToken);
    }

    public async Task<AuthSessionResult> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            throw AppException.Unauthorized("Invalid email or password.", "invalid_credentials");
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            throw AppException.TooManyRequests(
                "Account temporarily locked due to multiple failed sign-in attempts. Please try again later.",
                "account_locked");
        }

        var passwordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);
            throw AppException.Unauthorized("Invalid email or password.", "invalid_credentials");
        }

        await userManager.ResetAccessFailedCountAsync(user);
        logger.LogInformation("User signed in: {UserId}", user.Id);

        return await IssueSessionAsync(user, ipAddress, replacedToken: null, cancellationToken);
    }

    public async Task<AuthSessionResult> RefreshAsync(
        string rawRefreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw AppException.Unauthorized("Refresh token is missing.", "refresh_token_missing");
        }

        var tokenHash = tokenService.HashToken(rawRefreshToken);
        var existingToken = await dbContext.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            throw AppException.Unauthorized("Invalid refresh token.", "invalid_refresh_token");
        }

        // Reuse detection: if a revoked token is presented again, revoke all active tokens for the user
        if (existingToken.RevokedAt is not null)
        {
            logger.LogWarning("Refresh token reuse detected for user {UserId}. Revoking all active tokens.",
                existingToken.UserId);

            await RevokeAllUserTokensAsync(existingToken.UserId, cancellationToken);
            throw AppException.Unauthorized(
                "Session expired for security reasons. Please sign in again.",
                "refresh_token_reused");
        }

        if (existingToken.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            existingToken.RevokedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            throw AppException.Unauthorized("Refresh token has expired. Please sign in again.", "refresh_token_expired");
        }

        return await IssueSessionAsync(existingToken.User, ipAddress, existingToken, cancellationToken);
    }

    public async Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        var tokenHash = tokenService.HashToken(rawRefreshToken);
        var existingToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (existingToken is not null && existingToken.RevokedAt is null)
        {
            existingToken.RevokedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<AuthSessionResult> IssueSessionAsync(
        ApplicationUser user,
        string? ipAddress,
        RefreshToken? replacedToken,
        CancellationToken cancellationToken)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var (accessToken, accessExpiresAt) = tokenService.CreateAccessToken(user, roles);

        var rawRefreshToken = tokenService.GenerateRefreshToken();
        var refreshHash = tokenService.HashToken(rawRefreshToken);
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(_jwt.RefreshTokenDays);

        if (replacedToken is not null)
        {
            replacedToken.RevokedAt = DateTimeOffset.UtcNow;
            replacedToken.ReplacedByTokenHash = refreshHash;
        }

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAt = refreshExpiresAt,
            CreatedByIp = ipAddress
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        var expiresInSeconds = Math.Max(1, (int)(accessExpiresAt - DateTimeOffset.UtcNow).TotalSeconds);
        var response = new AuthResponse(accessToken, expiresInSeconds, MapUser(user, roles));

        return new AuthSessionResult(response, rawRefreshToken, refreshExpiresAt);
    }

    private async Task RevokeAllUserTokensAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    internal static UserSummaryDto MapUser(ApplicationUser user, IReadOnlyList<string> roles) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.CustomInstructions,
            roles,
            user.CreatedAt);
}
