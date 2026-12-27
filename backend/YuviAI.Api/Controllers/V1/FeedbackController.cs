using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YuviAI.Api.Configuration;
using YuviAI.Application.Abstractions;
using YuviAI.Application.DTOs.Feedback;

namespace YuviAI.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/messages/{messageId:guid}/feedback")]
[EnableRateLimiting(RateLimitPolicies.Api)]
public sealed class FeedbackController(IFeedbackService feedbackService) : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(typeof(MessageFeedbackDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageFeedbackDto>> SetFeedback(
        Guid messageId,
        [FromBody] MessageFeedbackRequest request,
        CancellationToken cancellationToken)
    {
        var result = await feedbackService.SetFeedbackAsync(messageId, request, cancellationToken);
        return Ok(result);
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteFeedback(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        await feedbackService.DeleteFeedbackAsync(messageId, cancellationToken);
        return NoContent();
    }
}
