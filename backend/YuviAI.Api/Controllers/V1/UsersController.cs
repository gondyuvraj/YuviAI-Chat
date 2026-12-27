using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YuviAI.Api.Configuration;
using YuviAI.Application.Abstractions;
using YuviAI.Application.DTOs.Auth;
using YuviAI.Application.DTOs.Users;

namespace YuviAI.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/users")]
[EnableRateLimiting(RateLimitPolicies.Api)]
public sealed class UsersController(
    IUserService userService,
    IValidator<UpdateProfileRequest> updateProfileValidator,
    IValidator<ChangePasswordRequest> changePasswordValidator) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserSummaryDto>> GetMe(CancellationToken cancellationToken)
    {
        var user = await userService.GetCurrentUserAsync(cancellationToken);
        return Ok(user);
    }

    [HttpPatch("me")]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserSummaryDto>> UpdateMe(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        await updateProfileValidator.ValidateAndThrowAsync(request, cancellationToken);
        var updated = await userService.UpdateProfileAsync(request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("me/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await changePasswordValidator.ValidateAndThrowAsync(request, cancellationToken);
        await userService.ChangePasswordAsync(request, cancellationToken);
        return NoContent();
    }
}
