using SiteDocs.Application.Abstractions;
using SiteDocs.Application.Documents;
using SiteDocs.Domain;

namespace SiteDocs.UnitTests.Fakes;

/// <summary>Hand-written fake. Possible only because the service depends on an interface (DIP).</summary>
public sealed class InMemoryDocumentRepository : IDocumentRepository
{
    private readonly List<Document> _pending = [];
    public List<Document> Saved { get; } = [];
    public bool FailOnSave { get; set; }

    public Task<Document?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Saved.FirstOrDefault(d => d.Id == id));

    public Task<PagedResult<Document>> ListAsync(DocumentListQuery query, CancellationToken ct)
        => Task.FromResult(new PagedResult<Document>(Saved.ToList(), Saved.Count, query.Page, query.PageSize));

    public Task<DocumentSummary> GetSummaryAsync(CancellationToken ct) => throw new NotSupportedException();

    public void Add(Document document) => _pending.Add(document);

    public void Remove(Document document) => Saved.Remove(document);

    public Task SaveChangesAsync(CancellationToken ct)
    {
        if (FailOnSave) throw new InvalidOperationException("Simulated database failure.");
        Saved.AddRange(_pending);
        _pending.Clear();
        return Task.CompletedTask;
    }
}
