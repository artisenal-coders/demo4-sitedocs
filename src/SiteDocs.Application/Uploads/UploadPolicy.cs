using Microsoft.Extensions.Options;
using SiteDocs.Application.Abstractions;
using SiteDocs.Application.Common;
using SiteDocs.Domain;

namespace SiteDocs.Application.Uploads;

/// <summary>
/// Validates uploads at the boundary. Never trusts the client's file name, extension or Content-Type:
/// the extension must be on the allowlist AND the first bytes must match it.
/// </summary>
public sealed class UploadPolicy(IOptions<UploadOptions> options) : IUploadPolicy
{
    private static readonly byte[] Pdf = "%PDF"u8.ToArray();
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04]; // .docx and .xlsx are zip containers
    private static readonly byte[] Ifc = "ISO-10303-21"u8.ToArray();

    // Open/closed: add a type here; nothing else changes.
    public static readonly IReadOnlyDictionary<string, FileType> AllowedTypes = new[]
    {
        new FileType(".pdf", "application/pdf", Pdf),
        new FileType(".png", "image/png", Png),
        new FileType(".jpg", "image/jpeg", Jpeg),
        new FileType(".jpeg", "image/jpeg", Jpeg),
        new FileType(".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", Zip),
        new FileType(".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Zip),
        new FileType(".ifc", "application/x-step", Ifc),
        new FileType(".csv", "text/csv", null),
        new FileType(".txt", "text/plain", null),
    }.ToDictionary(t => t.Extension, StringComparer.OrdinalIgnoreCase);

    public int HeaderLength => 16;

    public long MaxBytes => options.Value.MaxBytes;

    public UploadRules Rules => new(MaxBytes, AllowedTypes.Keys.ToList());

    public Result<FileType> Check(string fileName, long length, ReadOnlySpan<byte> header)
    {
        const string field = "file";
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > Document.FileNameMaxLength)
            return AppError.Validation($"File name is missing or longer than {Document.FileNameMaxLength} characters.", field);
        if (length <= 0)
            return AppError.Validation("File is empty.", field);
        if (length > MaxBytes)
            return AppError.Validation($"File is larger than {MaxBytes / (1024 * 1024)} MB.", field);

        var extension = Path.GetExtension(fileName);
        if (!AllowedTypes.TryGetValue(extension, out var type))
            return AppError.Validation(
                $"File type '{extension}' is not allowed. Allowed: {string.Join(", ", AllowedTypes.Keys)}.", field);

        if (type.Magic is not null && !header.StartsWith(type.Magic))
            return AppError.Validation($"File content does not match '{extension}'.", field);

        return type;
    }
}
