using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YuviAI.Infrastructure.Persistence;

namespace YuviAI.Api.Controllers.V1;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

        var payload = new
        {
            status = canConnect ? "healthy" : "degraded",
            service = "YuviAI Chat API",
            version = "v1",
            database = canConnect ? "connected" : "unreachable",
            timestamp = DateTimeOffset.UtcNow
        };

        return canConnect
            ? Ok(payload)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
