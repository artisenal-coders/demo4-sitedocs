using SiteDocs.Application.Documents;
using SiteDocs.Domain;

namespace SiteDocs.Application.Abstractions;

/// <summary>Persistence port. Application owns the interface; Infrastructure implements it (DIP).</summary>
public interface IDocumentRepository
{
    Task<Document?> GetAsync(Guid id, CancellationToken ct);
    Task<PagedResult<Document>> ListAsync(DocumentListQuery query, CancellationToken ct);
    Task<DocumentSummary> GetSummaryAsync(CancellationToken ct);
    void Add(Document document);
    void Remove(Document document);
    Task SaveChangesAsync(CancellationToken ct);
}
