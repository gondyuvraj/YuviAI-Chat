namespace YuviAI.Application.Abstractions;

using YuviAI.Application.Common;
using YuviAI.Application.DTOs.Conversations;
using YuviAI.Application.DTOs.Messages;

public interface IConversationService
{
    Task<PagedResult<ConversationSummaryDto>> ListAsync(
        ConversationQuery query,
        CancellationToken cancellationToken = default);

    Task<ConversationSummaryDto> CreateAsync(
        CreateConversationRequest request,
        CancellationToken cancellationToken = default);

    Task<ConversationSummaryDto> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<ConversationSummaryDto> UpdateAsync(
        Guid conversationId,
        UpdateConversationRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MessageDto>> ListMessagesAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);
}
