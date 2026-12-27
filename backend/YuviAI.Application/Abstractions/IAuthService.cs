namespace YuviAI.Application.Abstractions;

using YuviAI.Application.DTOs.Auth;

public interface IAuthService
{
    Task<AuthSessionResult> RegisterAsync(RegisterRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<AuthSessionResult> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<AuthSessionResult> RefreshAsync(string rawRefreshToken, string? ipAddress, CancellationToken cancellationToken = default);
    Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default);
}
