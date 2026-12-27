using Microsoft.EntityFrameworkCore;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.DTOs.Feedback;
using YuviAI.Domain.Entities;
using YuviAI.Domain.Enums;

namespace YuviAI.Infrastructure.Services;

public sealed class FeedbackService(
    IAppDbContext dbContext,
    ICurrentUserService currentUser) : IFeedbackService
{
    public async Task<MessageFeedbackDto> SetFeedbackAsync(
        Guid messageId,
        MessageFeedbackRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw AppException.Unauthorized();

        var message = await dbContext.Messages
            .AsNoTracking()
            .Where(m => m.Id == messageId && m.Conversation.UserId == userId)
            .Select(m => new { m.Id, m.Role })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw AppException.NotFound("Message not found.", "message_not_found");

        if (message.Role != MessageRole.Assistant)
        {
            throw AppException.BadRequest("Feedback can only be added to assistant replies.", "invalid_feedback_target");
        }

        var existing = await dbContext.MessageFeedbacks
            .FirstOrDefaultAsync(f => f.MessageId == messageId && f.UserId == userId, cancellationToken);

        if (existing is null)
        {
            existing = new MessageFeedback
            {
                MessageId = messageId,
                UserId = userId,
                IsPositive = request.IsPositive
            };
            dbContext.MessageFeedbacks.Add(existing);
        }
        else
        {
            existing.IsPositive = request.IsPositive;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new MessageFeedbackDto(existing.MessageId, existing.IsPositive, existing.UpdatedAt);
    }

    public async Task DeleteFeedbackAsync(
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw AppException.Unauthorized();

        var existing = await dbContext.MessageFeedbacks
            .FirstOrDefaultAsync(f => f.MessageId == messageId && f.UserId == userId, cancellationToken);

        if (existing is null)
        {
            return;
        }

        dbContext.MessageFeedbacks.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
