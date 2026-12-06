using Microsoft.EntityFrameworkCore;
using SiteDocs.Application.Abstractions;
using SiteDocs.Application.Documents;
using SiteDocs.Domain;

namespace SiteDocs.Infrastructure.Persistence;

internal sealed class DocumentRepository(AppDbContext db) : IDocumentRepository
{
    public Task<Document?> GetAsync(Guid id, CancellationToken ct)
        => db.Documents.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<PagedResult<Document>> ListAsync(DocumentListQuery query, CancellationToken ct)
    {
        var q = db.Documents.AsNoTracking(); // read-only: skip change tracking

        if (query.Category is { } category) q = q.Where(d => d.Category == category);
        if (query.Status is { } status) q = q.Where(d => d.Status == status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(d => d.Title.Contains(term) || d.OriginalFileName.Contains(term)); // parameterised LIKE
        }

        var pageSize = Math.Clamp(query.PageSize, 1, DocumentListQuery.MaxPageSize);
        var page = Math.Max(1, query.Page);

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(d => d.UploadedAtUtc).ThenBy(d => d.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Document>(items, total, page, pageSize);
    }

    public async Task<DocumentSummary> GetSummaryAsync(CancellationToken ct)
    {
        // Same DbContext = one query at a time, so these run in sequence on purpose.
        var byStatus = await db.Documents.GroupBy(d => d.Status)
            .Select(g => new { g.Key, Count = g.Count(), Bytes = g.Sum(d => d.SizeBytes) })
            .ToListAsync(ct);
        var byCategory = await db.Documents.GroupBy(d => d.Category)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var statusCounts = byStatus.ToDictionary(x => x.Key, x => x.Count);
        var categoryCounts = byCategory.ToDictionary(x => x.Key, x => x.Count);

        // Every enum value appears, so the UI never has gaps.
        return new DocumentSummary(
            Total: byStatus.Sum(x => x.Count),
            TotalBytes: byStatus.Sum(x => x.Bytes),
            ByStatus: Enum.GetValues<DocumentStatus>()
                .Select(s => new CountItem<DocumentStatus>(s, statusCounts.GetValueOrDefault(s))).ToList(),
            ByCategory: Enum.GetValues<DocumentCategory>()
                .Select(c => new CountItem<DocumentCategory>(c, categoryCounts.GetValueOrDefault(c))).ToList());
    }

    public void Add(Document document) => db.Documents.Add(document);

    public void Remove(Document document) => db.Documents.Remove(document);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
