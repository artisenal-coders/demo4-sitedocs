namespace SiteDocs.Application.Uploads;

/// <summary>An allowed file type. Magic = leading bytes the content must start with (null = plain text).</summary>
public sealed record FileType(string Extension, string ContentType, byte[]? Magic);

public sealed record UploadRules(long MaxBytes, IReadOnlyList<string> AllowedExtensions);
