namespace YuviAI.Application.DTOs.Users;

public sealed record UpdateProfileRequest(
    string DisplayName,
    string? CustomInstructions);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);
