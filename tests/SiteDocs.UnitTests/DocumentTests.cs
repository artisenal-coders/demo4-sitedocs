using SiteDocs.Domain;

namespace SiteDocs.UnitTests;

public class DocumentTests
{
    [Fact]
    public void Create_starts_as_draft_and_keeps_the_storage_path()
    {
        var doc = TestData.Document();

        Assert.Equal(DocumentStatus.Draft, doc.Status);
        Assert.Equal("2026/12/abc.pdf", doc.StoragePath);
        Assert.NotEqual(Guid.Empty, doc.Id);
    }

    [Theory]
    [InlineData(DocumentStatus.Draft, DocumentStatus.InReview, true)]
    [InlineData(DocumentStatus.InReview, DocumentStatus.Reviewed, true)]
    [InlineData(DocumentStatus.InReview, DocumentStatus.Rejected, true)]
    [InlineData(DocumentStatus.Rejected, DocumentStatus.Draft, true)]
    [InlineData(DocumentStatus.Draft, DocumentStatus.Reviewed, false)]   // cannot skip review
    [InlineData(DocumentStatus.Reviewed, DocumentStatus.Draft, false)]   // reviewed is final
    [InlineData(DocumentStatus.Draft, DocumentStatus.Draft, false)]
    public void TryChangeStatus_follows_the_workflow(DocumentStatus from, DocumentStatus to, bool allowed)
    {
        var doc = TestData.Document(from);

        Assert.Equal(allowed, doc.TryChangeStatus(to));
        Assert.Equal(allowed ? to : from, doc.Status);
    }

    [Fact]
    public void AllowedNextStatuses_matches_the_workflow()
        => Assert.Equal([DocumentStatus.Reviewed, DocumentStatus.Rejected], TestData.Document(DocumentStatus.InReview).AllowedNextStatuses);

    [Fact]
    public void Create_rejects_a_title_over_the_limit()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Document.Create(
            new string('x', Document.TitleMaxLength + 1), DocumentCategory.Other, "a.pdf", "application/pdf",
            new FileReference("a.pdf", 1, new string('a', 64)), TestData.Now));

    [Fact]
    public void Create_rejects_local_time()
        => Assert.Throws<ArgumentException>(() => Document.Create(
            "t", DocumentCategory.Other, "a.pdf", "application/pdf",
            new FileReference("a.pdf", 1, new string('a', 64)), DateTime.Now));
}
