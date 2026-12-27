using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YuviAI.Api.Configuration;
using YuviAI.Application.Abstractions;
using YuviAI.Application.DTOs.Admin;

namespace YuviAI.Api.Controllers.V1;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/v1/admin")]
[EnableRateLimiting(RateLimitPolicies.Api)]
public sealed class AdminController(IAdminService adminService) : ControllerBase
{
    [HttpGet("stats")]
    [ProducesResponseType(typeof(AdminStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdminStatsDto>> GetStats(CancellationToken cancellationToken)
    {
        var stats = await adminService.GetStatsAsync(cancellationToken);
        return Ok(stats);
    }
}
