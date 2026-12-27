using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YuviAI.Api.Configuration;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.DTOs.Messages;

namespace YuviAI.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/attachments")]
[EnableRateLimiting(RateLimitPolicies.Api)]
public sealed class AttachmentsController(IFileStorageService fileStorageService) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(AttachmentSummaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AttachmentSummaryDto>> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw AppException.BadRequest("Please choose a non-empty file to upload.", "empty_file");
        }

        await using var stream = file.OpenReadStream();
        var saved = await fileStorageService.SaveAttachmentAsync(
            file.FileName,
            file.ContentType,
            stream,
            file.Length,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, saved);
    }
}
