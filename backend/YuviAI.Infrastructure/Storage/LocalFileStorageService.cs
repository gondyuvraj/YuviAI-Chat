using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common;
using YuviAI.Application.Common.Options;
using YuviAI.Application.DTOs.Messages;
using YuviAI.Domain.Entities;
using YuviAI.Domain.Enums;

namespace YuviAI.Infrastructure.Storage;

public sealed class LocalFileStorageService(
    IAppDbContext dbContext,
    ICurrentUserService currentUser,
    IOptions<UploadOptions> uploadOptions,
    ILogger<LocalFileStorageService> logger) : IFileStorageService
{
    private readonly UploadOptions _options = uploadOptions.Value;

    private static readonly Dictionary<string, (AttachmentKind Kind, string CanonicalMime)> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = (AttachmentKind.Pdf, "application/pdf"),
            [".txt"] = (AttachmentKind.Text, "text/plain"),
            [".md"] = (AttachmentKind.Text, "text/plain"),
            [".csv"] = (AttachmentKind.Text, "text/csv"),
            [".json"] = (AttachmentKind.Text, "application/json"),
            [".xml"] = (AttachmentKind.Text, "application/xml"),
            [".log"] = (AttachmentKind.Text, "text/plain"),
            [".cs"] = (AttachmentKind.Text, "text/plain"),
            [".js"] = (AttachmentKind.Text, "text/plain"),
            [".jsx"] = (AttachmentKind.Text, "text/plain"),
            [".ts"] = (AttachmentKind.Text, "text/plain"),
            [".tsx"] = (AttachmentKind.Text, "text/plain"),
            [".py"] = (AttachmentKind.Text, "text/plain"),
            [".sql"] = (AttachmentKind.Text, "text/plain"),
            [".css"] = (AttachmentKind.Text, "text/plain"),
            [".html"] = (AttachmentKind.Text, "text/plain"),
            [".png"] = (AttachmentKind.Image, "image/png"),
            [".jpg"] = (AttachmentKind.Image, "image/jpeg"),
            [".jpeg"] = (AttachmentKind.Image, "image/jpeg"),
            [".webp"] = (AttachmentKind.Image, "image/webp"),
            [".gif"] = (AttachmentKind.Image, "image/gif")
        };

    public async Task<AttachmentSummaryDto> SaveAttachmentAsync(
        string originalFileName,
        string contentType,
        Stream fileStream,
        long length,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw AppException.Unauthorized();

        if (length <= 0)
        {
            throw AppException.BadRequest("The uploaded file is empty.", "empty_file");
        }

        if (length > _options.MaxFileSizeBytes)
        {
            var maxMb = _options.MaxFileSizeBytes / (1024 * 1024);
            throw AppException.BadRequest($"File size exceeds the {maxMb} MB limit.", "file_too_large");
        }

        var safeOriginalName = Path.GetFileName(originalFileName);
        var extension = Path.GetExtension(safeOriginalName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.TryGetValue(extension, out var spec))
        {
            throw AppException.BadRequest(
                "Supported files: PDF, images (PNG/JPG/WebP/GIF), TXT/MD/CSV/JSON, and common code files.",
                "unsupported_file_type");
        }

        using var memory = new MemoryStream((int)Math.Min(length, _options.MaxFileSizeBytes));
        await fileStream.CopyToAsync(memory, cancellationToken);
        var bytes = memory.ToArray();

        if (!ValidateMagicBytes(bytes, extension, spec.Kind))
        {
            throw AppException.BadRequest(
                "File contents do not match the declared file type.",
                "invalid_file_signature");
        }

        var rootDir = Path.GetFullPath(_options.StoragePath);
        Directory.CreateDirectory(rootDir);

        var storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var destinationPath = Path.GetFullPath(Path.Combine(rootDir, storedFileName));
        if (!destinationPath.StartsWith(rootDir, StringComparison.Ordinal))
        {
            throw AppException.BadRequest("Invalid file path.", "invalid_file_path");
        }

        await File.WriteAllBytesAsync(destinationPath, bytes, cancellationToken);

        string? extractedText = null;
        if (spec.Kind == AttachmentKind.Text)
        {
            extractedText = Truncate(Encoding.UTF8.GetString(bytes), _options.MaxExtractedTextChars);
        }
        else if (spec.Kind == AttachmentKind.Pdf)
        {
            extractedText = ExtractPdfText(bytes);
        }

        var attachment = new Attachment
        {
            UserId = userId,
            OriginalFileName = safeOriginalName.Length > 255 ? safeOriginalName[..255] : safeOriginalName,
            StoredFileName = storedFileName,
            ContentType = spec.CanonicalMime,
            Kind = spec.Kind,
            SizeBytes = bytes.LongLength,
            ExtractedText = extractedText
        };

        dbContext.Attachments.Add(attachment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AttachmentSummaryDto(
            attachment.Id,
            attachment.OriginalFileName,
            attachment.ContentType,
            attachment.Kind.ToString().ToLowerInvariant(),
            attachment.SizeBytes);
    }

    public async Task<byte[]?> ReadFileBytesAsync(
        string storedFileName,
        CancellationToken cancellationToken = default)
    {
        var safeName = Path.GetFileName(storedFileName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            return null;
        }

        var rootDir = Path.GetFullPath(_options.StoragePath);
        var fullPath = Path.GetFullPath(Path.Combine(rootDir, safeName));
        if (!fullPath.StartsWith(rootDir, StringComparison.Ordinal) || !File.Exists(fullPath))
        {
            return null;
        }

        return await File.ReadAllBytesAsync(fullPath, cancellationToken);
    }

    private string? ExtractPdfText(byte[] bytes)
    {
        try
        {
            using var document = PdfDocument.Open(bytes);
            var sb = new StringBuilder();
            foreach (var page in document.GetPages())
            {
                if (sb.Length >= _options.MaxExtractedTextChars)
                {
                    break;
                }

                sb.AppendLine(page.Text);
            }

            var text = sb.ToString().Trim();
            return string.IsNullOrWhiteSpace(text) ? null : Truncate(text, _options.MaxExtractedTextChars);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not extract text from uploaded PDF.");
            return null;
        }
    }

    private static bool ValidateMagicBytes(byte[] bytes, string extension, AttachmentKind kind)
    {
        if (kind == AttachmentKind.Text)
        {
            // Reject obvious binary files containing null bytes in the first 4KB
            var sampleLen = Math.Min(bytes.Length, 4096);
            for (var i = 0; i < sampleLen; i++)
            {
                if (bytes[i] == 0) return false;
            }
            return true;
        }

        return extension.ToLowerInvariant() switch
        {
            ".pdf" => bytes.Length >= 5 &&
                      bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D, // %PDF-
            ".png" => bytes.Length >= 8 &&
                      bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
            ".jpg" or ".jpeg" => bytes.Length >= 3 &&
                      bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            ".gif" => bytes.Length >= 6 &&
                      bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46,
            ".webp" => bytes.Length >= 12 &&
                      bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
                      bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50,
            _ => false
        };
    }

    private static string Truncate(string text, int maxChars) =>
        text.Length <= maxChars ? text : text[..maxChars] + "\n...[truncated]";
}
