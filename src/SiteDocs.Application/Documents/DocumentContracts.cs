using System.ComponentModel.DataAnnotations;
using SiteDocs.Domain;

namespace SiteDocs.Application.Documents;

/// <summary>API-facing shape. Never expose the entity: StoragePath stays server-side.</summary>
public sealed record DocumentDto(
    Guid Id, string Title, DocumentCategory Category, DocumentStatus Status,
    IReadOnlyList<DocumentStatus> AllowedNextStatuses,
    string OriginalFileName, string ContentType, long SizeBytes, DateTime UploadedAtUtc)
{
    public static DocumentDto From(Document d) => new(
        d.Id, d.Title, d.Category, d.Status, d.AllowedNextStatuses,
        d.OriginalFileName, d.ContentType, d.SizeBytes,
        DateTime.SpecifyKind(d.UploadedAtUtc, DateTimeKind.Utc)); // DB drops Kind; JSON needs the 'Z'
}

/// <summary>Transport-neutral upload input. The API adapts IFormFile into this; Application never sees HTTP.</summary>
public sealed record UploadDocumentCommand(
    Stream Content, string FileName, long Length, string? Title, DocumentCategory Category);

public sealed record FileDownload(Stream Content, string ContentType, string FileName);

public sealed class DocumentListQuery
{
    public const int MaxPageSize = 100;

    public DocumentCategory? Category { get; init; }
    public DocumentStatus? Status { get; init; }
    [StringLength(100)] public string? Search { get; init; }
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, MaxPageSize)] public int PageSize { get; init; } = 24; // bounded: no "return everything"
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) => new(Items.Select(map).ToList(), Total, Page, PageSize);
}

public sealed record CountItem<TKey>(TKey Key, int Count);

public sealed record DocumentSummary(
    int Total, long TotalBytes,
    IReadOnlyList<CountItem<DocumentStatus>> ByStatus,
    IReadOnlyList<CountItem<DocumentCategory>> ByCategory);
