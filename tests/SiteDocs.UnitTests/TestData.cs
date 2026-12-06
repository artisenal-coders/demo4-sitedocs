using SiteDocs.Domain;

namespace SiteDocs.UnitTests;

/// <summary>Shared builders: one place to create valid test objects (DRY).</summary>
internal static class TestData
{
    public static readonly byte[] PdfBytes = "%PDF-1.7\n% test document\n"u8.ToArray();
    public static readonly DateTime Now = new(2026, 12, 6, 9, 30, 0, DateTimeKind.Utc);

    public static Document Document(DocumentStatus status = DocumentStatus.Draft)
    {
        var doc = SiteDocs.Domain.Document.Create(
            "Level 01 Floor Plan", DocumentCategory.Architectural, "AR-B-01-01.pdf", "application/pdf",
            new FileReference("2026/12/abc.pdf", 1024, new string('a', 64)), Now);

        // Walk the real workflow to reach the requested state: no reflection, no back doors.
        DocumentStatus[] path = status switch
        {
            DocumentStatus.Draft => [],
            DocumentStatus.InReview => [DocumentStatus.InReview],
            DocumentStatus.Reviewed => [DocumentStatus.InReview, DocumentStatus.Reviewed],
            DocumentStatus.Rejected => [DocumentStatus.InReview, DocumentStatus.Rejected],
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };
        foreach (var step in path) doc.TryChangeStatus(step);
        return doc;
    }
}
