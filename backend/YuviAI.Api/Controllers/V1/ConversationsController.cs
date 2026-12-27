using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YuviAI.Api.Configuration;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.DTOs.Conversations;
using YuviAI.Application.DTOs.Messages;

namespace YuviAI.Api.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/conversations")]
[EnableRateLimiting(RateLimitPolicies.Api)]
public sealed class ConversationsController(
    IConversationService conversationService,
    IValidator<ConversationQuery> queryValidator,
    IValidator<CreateConversationRequest> createValidator,
    IValidator<UpdateConversationRequest> updateValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ConversationSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ConversationSummaryDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = new ConversationQuery(page, pageSize, search);
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var result = await conversationService.ListAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ConversationSummaryDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ConversationSummaryDto>> Create(
        [FromBody] CreateConversationRequest? request,
        CancellationToken cancellationToken = default)
    {
        var payload = request ?? new CreateConversationRequest();
        await createValidator.ValidateAndThrowAsync(payload, cancellationToken);

        var created = await conversationService.CreateAsync(payload, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ConversationSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationSummaryDto>> GetById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var conversation = await conversationService.GetByIdAsync(id, cancellationToken);
        return Ok(conversation);
    }

    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(ConversationSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConversationSummaryDto>> Update(
        Guid id,
        [FromBody] UpdateConversationRequest request,
        CancellationToken cancellationToken = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var updated = await conversationService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await conversationService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/messages")]
    [ProducesResponseType(typeof(IReadOnlyList<MessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> ListMessages(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var messages = await conversationService.ListMessagesAsync(id, cancellationToken);
        return Ok(messages);
    }
}
