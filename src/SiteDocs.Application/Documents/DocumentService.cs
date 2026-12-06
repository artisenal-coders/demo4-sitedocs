using SiteDocs.Application.Abstractions;
using SiteDocs.Application.Common;
using SiteDocs.Domain;

namespace SiteDocs.Application.Documents;

/// <summary>
/// Orchestrates use cases. Knows nothing about HTTP, EF Core or the disk:
/// it talks to ports (IDocumentRepository, IFileStore, IUploadPolicy) so each part is testable alone.
/// </summary>
public sealed class DocumentService(
    IDocumentRepository repository,
    IFileStore fileStore,
    IUploadPolicy uploadPolicy,
    TimeProvider clock) : IDocumentService
{
    private static AppError DocumentNotFound(Guid id) => AppError.NotFound($"Document {id} was not found.");

    public async Task<Result<DocumentDto>> UploadAsync(UploadDocumentCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!command.Content.CanSeek)
            throw new ArgumentException("Upload stream must be seekable.", nameof(command));

        var title = ResolveTitle(command);
        if (title.Length > Document.TitleMaxLength)
            return AppError.Validation($"Title must be {Document.TitleMaxLength} characters or fewer.", "title");
        if (!Enum.IsDefined(command.Category))
            return AppError.Validation("Unknown category.", "category");

        var header = new byte[uploadPolicy.HeaderLength];
        var read = await command.Content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        command.Content.Position = 0;

        var check = uploadPolicy.Check(command.FileName, command.Length, header.AsSpan(0, read));
        if (check.Error is { } error) return error;
        var type = check.Value!;

        var file = await fileStore.SaveAsync(command.Content, type.Extension.ToLowerInvariant(), ct);
        var document = Document.Create(
            title, command.Category, Path.GetFileName(command.FileName), type.ContentType,
            file, clock.GetUtcNow().UtcDateTime);

        repository.Add(document);
        try
        {
            await repository.SaveChangesAsync(ct);
        }
        catch
        {
            fileStore.Delete(file.StoragePath); // compensate: no orphan file when the DB write fails
            throw;
        }

        return DocumentDto.From(document);
    }

    public async Task<PagedResult<DocumentDto>> ListAsync(DocumentListQuery query, CancellationToken ct)
        => (await repository.ListAsync(query, ct)).Map(DocumentDto.From);

    public Task<DocumentSummary> GetSummaryAsync(CancellationToken ct) => repository.GetSummaryAsync(ct);

    public async Task<Result<FileDownload>> OpenFileAsync(Guid id, CancellationToken ct)
    {
        var document = await repository.GetAsync(id, ct);
        if (document is null) return DocumentNotFound(id);

        var stream = fileStore.OpenRead(document.StoragePath);
        if (stream is null) return AppError.NotFound($"The file for document {id} is missing from storage.");

        return new FileDownload(stream, document.ContentType, document.OriginalFileName);
    }

    public async Task<Result<DocumentDto>> ChangeStatusAsync(Guid id, DocumentStatus status, CancellationToken ct)
    {
        var document = await repository.GetAsync(id, ct);
        if (document is null) return DocumentNotFound(id);
        if (!document.TryChangeStatus(status))
            return AppError.Conflict($"A {document.Status} document cannot move to {status}.");

        await repository.SaveChangesAsync(ct);
        return DocumentDto.From(document);
    }

    public async Task<Result<Unit>> DeleteAsync(Guid id, CancellationToken ct)
    {
        var document = await repository.GetAsync(id, ct);
        if (document is null) return DocumentNotFound(id);

        repository.Remove(document);
        await repository.SaveChangesAsync(ct);
        fileStore.Delete(document.StoragePath); // row first: an orphan file is harmless, a dangling row is not
        return Unit.Value;
    }

    private static string ResolveTitle(UploadDocumentCommand command)
    {
        if (!string.IsNullOrWhiteSpace(command.Title)) return command.Title.Trim();
        var fromName = Path.GetFileNameWithoutExtension(command.FileName).Trim();
        if (fromName.Length == 0) return "Untitled";
        return fromName.Length > Document.TitleMaxLength ? fromName[..Document.TitleMaxLength] : fromName;
    }
}
