using SiteDocs.Application.Common;
using SiteDocs.Domain;

namespace SiteDocs.Application.Documents;

/// <summary>Use cases for the document register. One interface, one reason to change.</summary>
public interface IDocumentService
{
    Task<Result<DocumentDto>> UploadAsync(UploadDocumentCommand command, CancellationToken ct);
    Task<PagedResult<DocumentDto>> ListAsync(DocumentListQuery query, CancellationToken ct);
    Task<DocumentSummary> GetSummaryAsync(CancellationToken ct);
    Task<Result<FileDownload>> OpenFileAsync(Guid id, CancellationToken ct);
    Task<Result<DocumentDto>> ChangeStatusAsync(Guid id, DocumentStatus status, CancellationToken ct);
    Task<Result<Unit>> DeleteAsync(Guid id, CancellationToken ct);
}
