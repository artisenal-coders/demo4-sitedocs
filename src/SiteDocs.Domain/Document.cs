namespace SiteDocs.Domain;

/// <summary>
/// Aggregate root. Owns its invariants and the review workflow.
/// State changes only through methods, never through public setters.
/// </summary>
public sealed class Document
{
    // Single source of truth for limits: used by validation, EF mapping and the API.
    public const int TitleMaxLength = 200;
    public const int FileNameMaxLength = 255;
    public const int ContentTypeMaxLength = 128;
    public const int StoragePathMaxLength = 260;
    public const int Sha256Length = 64;

    private static readonly Dictionary<DocumentStatus, DocumentStatus[]> Transitions = new()
    {
        [DocumentStatus.Draft] = [DocumentStatus.InReview],
        [DocumentStatus.InReview] = [DocumentStatus.Reviewed, DocumentStatus.Rejected],
        [DocumentStatus.Rejected] = [DocumentStatus.Draft],
        [DocumentStatus.Reviewed] = [],
    };

    private Document() { } // EF Core materialization

    public Guid Id { get; private set; }
    public string Title { get; private set; } = "";
    public DocumentCategory Category { get; private set; }
    public DocumentStatus Status { get; private set; }
    public string OriginalFileName { get; private set; } = "";
    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }
    public string Sha256 { get; private set; } = "";
    public string StoragePath { get; private set; } = "";
    public DateTime UploadedAtUtc { get; private set; }

    public IReadOnlyList<DocumentStatus> AllowedNextStatuses => Transitions[Status];

    public static Document Create(
        string title, DocumentCategory category, string originalFileName,
        string contentType, FileReference file, DateTime uploadedAtUtc)
    {
        // Guards = last line of defence. User-facing validation happens earlier, in Application.
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(originalFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentException.ThrowIfNullOrWhiteSpace(file.StoragePath);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(title.Length, TitleMaxLength, nameof(title));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(originalFileName.Length, FileNameMaxLength, nameof(originalFileName));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(file.SizeBytes, nameof(file));
        if (!Enum.IsDefined(category)) throw new ArgumentOutOfRangeException(nameof(category));
        if (uploadedAtUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Must be UTC.", nameof(uploadedAtUtc));

        return new Document
        {
            Id = Guid.CreateVersion7(), // time-ordered: friendlier to clustered indexes than random v4
            Title = title.Trim(),
            Category = category,
            Status = DocumentStatus.Draft,
            OriginalFileName = originalFileName,
            ContentType = contentType,
            SizeBytes = file.SizeBytes,
            Sha256 = file.Sha256,
            StoragePath = file.StoragePath,
            UploadedAtUtc = uploadedAtUtc,
        };
    }

    public bool CanTransitionTo(DocumentStatus next) => Transitions[Status].Contains(next);

    /// <returns>False when the workflow does not allow the move. State is unchanged.</returns>
    public bool TryChangeStatus(DocumentStatus next)
    {
        if (!CanTransitionTo(next)) return false;
        Status = next;
        return true;
    }
}
