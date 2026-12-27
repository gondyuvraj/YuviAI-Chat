namespace YuviAI.Application.Abstractions;

using YuviAI.Application.Common;

public interface IAiProvider
{
    string ProviderName { get; }
    string ModelName { get; }

    IAsyncEnumerable<AiStreamChunk> StreamResponseAsync(
        AiRequest request,
        CancellationToken cancellationToken = default);

    Task<string> GenerateTitleAsync(
        string firstUserMessage,
        CancellationToken cancellationToken = default);
}
