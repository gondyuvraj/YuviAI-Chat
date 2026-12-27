namespace YuviAI.Application.Abstractions;

using YuviAI.Application.DTOs.Auth;
using YuviAI.Application.DTOs.Users;

public interface IUserService
{
    Task<UserSummaryDto> GetCurrentUserAsync(CancellationToken cancellationToken = default);
    Task<UserSummaryDto> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
}
