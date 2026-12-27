namespace YuviAI.Application.Abstractions;

using YuviAI.Application.DTOs.Admin;
using YuviAI.Application.DTOs.Feedback;
using YuviAI.Application.DTOs.Messages;

public interface IFileStorageService
{
    Task<AttachmentSummaryDto> SaveAttachmentAsync(
        string originalFileName,
        string contentType,
        Stream fileStream,
        long length,
        CancellationToken cancellationToken = default);

    Task<byte[]?> ReadFileBytesAsync(
        string storedFileName,
        CancellationToken cancellationToken = default);
}

public interface IFeedbackService
{
    Task<MessageFeedbackDto> SetFeedbackAsync(
        Guid messageId,
        MessageFeedbackRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteFeedbackAsync(
        Guid messageId,
        CancellationToken cancellationToken = default);
}

public interface IAdminService
{
    Task<AdminStatsDto> GetStatsAsync(CancellationToken cancellationToken = default);
}
