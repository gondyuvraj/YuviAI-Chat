using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.Common.Options;
using YuviAI.Application.DTOs.Messages;
using YuviAI.Domain.Entities;
using YuviAI.Domain.Enums;

namespace YuviAI.Infrastructure.Services;

public sealed class ChatStreamingService(
    IAppDbContext dbContext,
    ICurrentUserService currentUser,
    IAiProvider aiProvider,
    IContextWindowBuilder contextWindowBuilder,
    IFileStorageService fileStorageService,
    IOptions<GeminiOptions> geminiOptions,
    ILogger<ChatStreamingService> logger) : IChatStreamingService
{
    private readonly GeminiOptions _options = geminiOptions.Value;

    public async IAsyncEnumerable<SseEventPayload> SendMessageStreamAsync(
        Guid conversationId,
        SendMessageRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var conversation = await LoadOwnedConversationAsync(conversationId, userId, cancellationToken);
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw AppException.Unauthorized();

        var existingCount = await dbContext.Messages
            .CountAsync(m => m.ConversationId == conversationId, cancellationToken);
        var isFirstUserMessage = existingCount == 0;

        var userMessage = new Message
        {
            ConversationId = conversationId,
            Role = MessageRole.User,
            Content = request.Content.Trim(),
            TokenCount = contextWindowBuilder.EstimateTokens(request.Content),
            Status = MessageStatus.Completed
        };

        dbContext.Messages.Add(userMessage);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Link any uploaded attachments belonging to this user
        if (request.AttachmentIds is { Count: > 0 })
        {
            var attachments = await dbContext.Attachments
                .Where(a => request.AttachmentIds.Contains(a.Id) && a.UserId == userId)
                .ToListAsync(cancellationToken);

            foreach (var attachment in attachments)
            {
                attachment.ConversationId = conversationId;
                attachment.MessageId = userMessage.Id;
            }

            if (attachments.Count > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        string? generatedTitle = null;
        if (isFirstUserMessage && string.Equals(conversation.Title, "New Chat", StringComparison.Ordinal))
        {
            generatedTitle = await aiProvider.GenerateTitleAsync(userMessage.Content, cancellationToken);
            conversation.Title = generatedTitle;
        }

        conversation.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await foreach (var evt in StreamAndPersistAssistantReplyAsync(
            conversation, user, userMessage.Id, generatedTitle, cancellationToken))
        {
            yield return evt;
        }
    }

    public async IAsyncEnumerable<SseEventPayload> RegenerateLastReplyStreamAsync(
        Guid conversationId,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var conversation = await LoadOwnedConversationAsync(conversationId, userId, cancellationToken);
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw AppException.Unauthorized();

        var orderedMessages = await dbContext.Messages
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        var lastUserMessage = orderedMessages.LastOrDefault(m => m.Role == MessageRole.User)
            ?? throw AppException.BadRequest("There is no user message to regenerate a reply for.", "no_user_message");

        // Remove any assistant message(s) after the last user message
        var trailingAssistants = orderedMessages
            .SkipWhile(m => m.Id != lastUserMessage.Id)
            .Skip(1)
            .ToList();

        if (trailingAssistants.Count > 0)
        {
            dbContext.Messages.RemoveRange(trailingAssistants);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await foreach (var evt in StreamAndPersistAssistantReplyAsync(
            conversation, user, lastUserMessage.Id, newTitle: null, cancellationToken))
        {
            yield return evt;
        }
    }

    public async IAsyncEnumerable<SseEventPayload> EditLastUserMessageStreamAsync(
        Guid conversationId,
        Guid messageId,
        EditLastMessageRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var conversation = await LoadOwnedConversationAsync(conversationId, userId, cancellationToken);
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw AppException.Unauthorized();

        var orderedMessages = await dbContext.Messages
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        var lastUserMessage = orderedMessages.LastOrDefault(m => m.Role == MessageRole.User)
            ?? throw AppException.NotFound("Message not found.", "message_not_found");

        if (lastUserMessage.Id != messageId)
        {
            throw AppException.BadRequest(
                "Only the most recent user message in a conversation can be edited.",
                "not_last_user_message");
        }

        lastUserMessage.Content = request.Content.Trim();
        lastUserMessage.TokenCount = contextWindowBuilder.EstimateTokens(lastUserMessage.Content);

        // Remove assistant replies generated after this message
        var trailingMessages = orderedMessages
            .SkipWhile(m => m.Id != lastUserMessage.Id)
            .Skip(1)
            .ToList();

        if (trailingMessages.Count > 0)
        {
            dbContext.Messages.RemoveRange(trailingMessages);
        }

        conversation.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await foreach (var evt in StreamAndPersistAssistantReplyAsync(
            conversation, user, lastUserMessage.Id, newTitle: null, cancellationToken))
        {
            yield return evt;
        }
    }

    private async IAsyncEnumerable<SseEventPayload> StreamAndPersistAssistantReplyAsync(
        Conversation conversation,
        ApplicationUser user,
        Guid userMessageId,
        string? newTitle,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var history = await dbContext.Messages
            .AsNoTracking()
            .Include(m => m.Attachments)
            .Where(m => m.ConversationId == conversation.Id)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        var aiMessages = new List<AiMessageInput>(history.Count);
        foreach (var m in history)
        {
            List<AiAttachmentInput>? attachmentInputs = null;
            if (m.Attachments.Count > 0)
            {
                attachmentInputs = new List<AiAttachmentInput>(m.Attachments.Count);
                foreach (var a in m.Attachments)
                {
                    byte[]? inlineBytes = null;
                    if (a.Kind == AttachmentKind.Image)
                    {
                        inlineBytes = await fileStorageService.ReadFileBytesAsync(a.StoredFileName, cancellationToken);
                    }

                    attachmentInputs.Add(new AiAttachmentInput(
                        a.OriginalFileName,
                        a.ContentType,
                        a.Kind,
                        a.ExtractedText,
                        inlineBytes));
                }
            }

            aiMessages.Add(new AiMessageInput(m.Role, m.Content, attachmentInputs));
        }

        var aiRequest = contextWindowBuilder.BuildRequest(
            user.CustomInstructions,
            aiMessages,
            _options.MaxContextTokens);

        var assistantMessage = new Message
        {
            ConversationId = conversation.Id,
            Role = MessageRole.Assistant,
            Content = string.Empty,
            Model = aiProvider.ModelName,
            Status = MessageStatus.Completed,
            CreatedAt = DateTimeOffset.UtcNow
        };

        // Guarantee assistant message strictly follows the triggering user message even on fast clocks
        var userCreatedAt = history.FirstOrDefault(m => m.Id == userMessageId)?.CreatedAt;
        if (userCreatedAt.HasValue && assistantMessage.CreatedAt <= userCreatedAt.Value)
        {
            assistantMessage.CreatedAt = userCreatedAt.Value.AddMilliseconds(1);
        }

        dbContext.Messages.Add(assistantMessage);
        await dbContext.SaveChangesAsync(cancellationToken);

        yield return new SseEventPayload("meta", new
        {
            conversationId = conversation.Id,
            userMessageId,
            assistantMessageId = assistantMessage.Id,
            model = aiProvider.ModelName,
            provider = aiProvider.ProviderName,
            title = newTitle
        });

        var contentBuilder = new StringBuilder();
        var stopwatch = Stopwatch.StartNew();
        var finalStatus = MessageStatus.Completed;
        int? promptTokens = null;
        int? completionTokens = null;
        int? totalTokens = null;
        string? errorCode = null;
        string? errorMessage = null;

        await using var enumerator = aiProvider.StreamResponseAsync(aiRequest, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            AiStreamChunk chunk;
            try
            {
                if (!await enumerator.MoveNextAsync())
                {
                    break;
                }

                chunk = enumerator.Current;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                finalStatus = MessageStatus.Stopped;
                break;
            }
            catch (AppException ex)
            {
                finalStatus = MessageStatus.Error;
                errorCode = ex.ErrorCode;
                errorMessage = ex.Message;
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected AI streaming error on conversation {ConversationId}", conversation.Id);
                finalStatus = MessageStatus.Error;
                errorCode = "ai_stream_failed";
                errorMessage = "Something went wrong while generating the response. Please try again.";
                break;
            }

            if (chunk.PromptTokens.HasValue) promptTokens = chunk.PromptTokens;
            if (chunk.CompletionTokens.HasValue) completionTokens = chunk.CompletionTokens;
            if (chunk.TotalTokens.HasValue) totalTokens = chunk.TotalTokens;

            if (!string.IsNullOrEmpty(chunk.TextDelta))
            {
                contentBuilder.Append(chunk.TextDelta);
                yield return new SseEventPayload("delta", new { text = chunk.TextDelta });
            }
        }

        stopwatch.Stop();

        var finalText = contentBuilder.ToString();
        if (finalStatus == MessageStatus.Error && string.IsNullOrWhiteSpace(finalText))
        {
            finalText = errorMessage ?? "Unable to generate a response right now.";
        }

        var estPromptTokens = promptTokens ?? aiMessages.Sum(m => contextWindowBuilder.EstimateTokens(m.Content));
        var estCompletionTokens = completionTokens ?? contextWindowBuilder.EstimateTokens(finalText);
        var estTotalTokens = totalTokens ?? (estPromptTokens + estCompletionTokens);

        // Persist final state with CancellationToken.None so Stop still saves partial text safely
        assistantMessage.Content = finalText;
        assistantMessage.TokenCount = estCompletionTokens;
        assistantMessage.Status = finalStatus;
        conversation.UpdatedAt = DateTimeOffset.UtcNow;

        dbContext.UsageLogs.Add(new UsageLog
        {
            UserId = user.Id,
            ConversationId = conversation.Id,
            MessageId = assistantMessage.Id,
            Provider = aiProvider.ProviderName,
            Model = aiProvider.ModelName,
            PromptTokens = estPromptTokens,
            CompletionTokens = estCompletionTokens,
            TotalTokens = estTotalTokens,
            LatencyMs = (int)stopwatch.ElapsedMilliseconds
        });

        await dbContext.SaveChangesAsync(CancellationToken.None);

        if (finalStatus == MessageStatus.Error)
        {
            yield return new SseEventPayload("error", new
            {
                code = errorCode ?? "ai_stream_failed",
                message = errorMessage ?? "Unable to generate a response right now.",
                messageId = assistantMessage.Id
            });
            yield break;
        }

        yield return new SseEventPayload("done", new
        {
            messageId = assistantMessage.Id,
            status = finalStatus.ToString().ToLowerInvariant(),
            tokenCount = estCompletionTokens,
            totalTokens = estTotalTokens,
            model = aiProvider.ModelName,
            title = newTitle
        });
    }

    private async Task<Conversation> LoadOwnedConversationAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Conversations
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, cancellationToken)
            ?? throw AppException.NotFound("Conversation not found.", "conversation_not_found");
    }

    private Guid RequireUserId() =>
        currentUser.UserId ?? throw AppException.Unauthorized();
}
