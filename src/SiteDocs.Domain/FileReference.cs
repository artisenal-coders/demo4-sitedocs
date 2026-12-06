namespace SiteDocs.Domain;

/// <summary>
/// Where a stored file lives and what it is. StoragePath is relative to the storage root
/// (e.g. "2026/12/3f2a….pdf"), so the root can move without a data migration.
/// </summary>
public sealed record FileReference(string StoragePath, long SizeBytes, string Sha256);
