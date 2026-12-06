using SiteDocs.Domain;

namespace SiteDocs.Application.Abstractions;

/// <summary>File storage port. Local disk today; S3 or Azure Blob tomorrow, with no change above this line.</summary>
public interface IFileStore
{
    /// <param name="extension">Already validated, e.g. ".pdf".</param>
    Task<FileReference> SaveAsync(Stream content, string extension, CancellationToken ct);

    /// <returns>Null when the file is missing.</returns>
    Stream? OpenRead(string storagePath);

    void Delete(string storagePath);
}
