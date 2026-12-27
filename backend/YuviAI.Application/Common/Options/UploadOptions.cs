namespace YuviAI.Application.Common.Options;

public sealed class UploadOptions
{
    public const string SectionName = "Uploads";
    public string StoragePath { get; set; } = "uploads";
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024; // 5 MB
    public int MaxExtractedTextChars { get; set; } = 20000;
}
