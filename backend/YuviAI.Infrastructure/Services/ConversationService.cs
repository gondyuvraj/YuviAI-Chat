using Microsoft.EntityFrameworkCore;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.DTOs.Conversations;
using YuviAI.Application.DTOs.Messages;
using YuviAI.Domain.Entities;

namespace YuviAI.Infrastructure.Services;

public sealed class ConversationService(
    IAppDbContext dbContext,
    ICurrentUserService currentUser) : IConversationService
{
    public async Task<PagedResult<ConversationSummaryDto>> ListAsync(
        ConversationQuery query,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var dbQuery = dbContext.Conversations
            .AsNoTracking()
            .Where(c => c.UserId == userId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            dbQuery = dbQuery.Where(c =>
                c.Title.ToLower().Contains(term) ||
                c.Messages.Any(m => m.Content.ToLower().Contains(term)));
        }

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var items = await dbQuery
            .OrderByDescending(c => c.IsPinned)
            .ThenByDescending(c => c.UpdatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new ConversationSummaryDto(
                c.Id,
                c.Title,
                c.IsPinned,
                c.Messages.Count,
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ConversationSummaryDto>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task<ConversationSummaryDto> CreateAsync(
        CreateConversationRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var title = string.IsNullOrWhiteSpace(request.Title)
            ? "New Chat"
            : request.Title.Trim();

        var conversation = new Conversation
        {
            UserId = userId,
            Title = title
        };

        dbContext.Conversations.Add(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ConversationSummaryDto(
            conversation.Id,
            conversation.Title,
            conversation.IsPinned,
            0,
            conversation.CreatedAt,
            conversation.UpdatedAt);
    }

    public async Task<ConversationSummaryDto> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var dto = await dbContext.Conversations
            .AsNoTracking()
            .Where(c => c.Id == conversationId && c.UserId == userId)
            .Select(c => new ConversationSummaryDto(
                c.Id,
                c.Title,
                c.IsPinned,
                c.Messages.Count,
                c.CreatedAt,
                c.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return dto ?? throw AppException.NotFound("Conversation not found.", "conversation_not_found");
    }

    public async Task<ConversationSummaryDto> UpdateAsync(
        Guid conversationId,
        UpdateConversationRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var conversation = await dbContext.Conversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.", "conversation_not_found");

        if (request.Title is not null)
        {
            conversation.Title = request.Title.Trim();
        }

        if (request.IsPinned.HasValue)
        {
            conversation.IsPinned = request.IsPinned.Value;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new ConversationSummaryDto(
            conversation.Id,
            conversation.Title,
            conversation.IsPinned,
            conversation.Messages.Count,
            conversation.CreatedAt,
            conversation.UpdatedAt);
    }

    public async Task DeleteAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var conversation = await dbContext.Conversations
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.", "conversation_not_found");

        conversation.IsDeleted = true;
        conversation.DeletedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MessageDto>> ListMessagesAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        var ownsConversation = await dbContext.Conversations
            .AsNoTracking()
            .AnyAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken);

        if (!ownsConversation)
        {
            throw AppException.NotFound("Conversation not found.", "conversation_not_found");
        }

        var messages = await dbContext.Messages
            .AsNoTracking()
            .Include(m => m.Attachments)
            .Include(m => m.Feedbacks.Where(f => f.UserId == userId))
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

        return messages.Select(m => new MessageDto(
            m.Id,
            m.ConversationId,
            m.Role.ToString().ToLowerInvariant(),
            m.Content,
            m.TokenCount,
            m.Model,
            m.Status.ToString().ToLowerInvariant(),
            m.Feedbacks.FirstOrDefault()?.IsPositive,
            m.Attachments
                .Select(a => new AttachmentSummaryDto(
                    a.Id,
                    a.OriginalFileName,
                    a.ContentType,
                    a.Kind.ToString().ToLowerInvariant(),
                    a.SizeBytes))
                .ToList(),
            m.CreatedAt,
            m.UpdatedAt)).ToList();
    }

    private Guid RequireUserId() =>
        currentUser.UserId ?? throw AppException.Unauthorized();
}
