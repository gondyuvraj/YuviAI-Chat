using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.DTOs.Auth;
using YuviAI.Application.DTOs.Users;
using YuviAI.Domain.Entities;

namespace YuviAI.Infrastructure.Identity;

public sealed class UserService(
    UserManager<ApplicationUser> userManager,
    IAppDbContext dbContext,
    ICurrentUserService currentUser) : IUserService
{
    public async Task<UserSummaryDto> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var user = await RequireCurrentUserAsync();
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return AuthService.MapUser(user, roles);
    }

    public async Task<UserSummaryDto> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await RequireCurrentUserAsync();
        user.DisplayName = request.DisplayName.Trim();
        user.CustomInstructions = string.IsNullOrWhiteSpace(request.CustomInstructions)
            ? null
            : request.CustomInstructions.Trim();

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var message = string.Join(" ", result.Errors.Select(e => e.Description));
            throw AppException.BadRequest(message, "profile_update_failed");
        }

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return AuthService.MapUser(user, roles);
    }

    public async Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await RequireCurrentUserAsync();
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var message = string.Join(" ", result.Errors.Select(e => e.Description));
            throw AppException.BadRequest(message, "password_change_failed");
        }

        // Revoke all active refresh tokens after a password change
        var now = DateTimeOffset.UtcNow;
        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<ApplicationUser> RequireCurrentUserAsync()
    {
        var userId = currentUser.UserId
            ?? throw AppException.Unauthorized();

        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw AppException.Unauthorized("User account no longer exists.");

        return user;
    }
}
