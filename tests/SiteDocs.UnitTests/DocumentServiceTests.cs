using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using SiteDocs.Application.Common;
using SiteDocs.Application.Documents;
using SiteDocs.Application.Uploads;
using SiteDocs.Domain;
using SiteDocs.UnitTests.Fakes;

namespace SiteDocs.UnitTests;

public class DocumentServiceTests
{
    private readonly InMemoryDocumentRepository _repo = new();
    private readonly InMemoryFileStore _files = new();
    private readonly DocumentService _service;

    public DocumentServiceTests()
    {
        var policy = new UploadPolicy(Options.Create(new UploadOptions { MaxBytes = 1024 * 1024 }));
        _service = new DocumentService(_repo, _files, policy, new FakeTimeProvider(TestData.Now));
    }

    private static UploadDocumentCommand Command(byte[] bytes, string fileName = "AR-B-01-01.pdf", string? title = null)
        => new(new MemoryStream(bytes), fileName, bytes.Length, title, DocumentCategory.Architectural);

    [Fact]
    public async Task Upload_stores_the_file_and_saves_its_path_in_the_record()
    {
        var result = await _service.UploadAsync(Command(TestData.PdfBytes), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var saved = Assert.Single(_repo.Saved);
        Assert.True(_files.Files.ContainsKey(saved.StoragePath));
        Assert.Equal(TestData.PdfBytes, _files.Files[saved.StoragePath]); // whole file kept, header read did not eat bytes
        Assert.Equal("AR-B-01-01", result.Value!.Title);                  // title defaults to file name
        Assert.Equal(TestData.Now, result.Value.UploadedAtUtc);
    }

    [Fact]
    public async Task Upload_rejects_disguised_files_without_touching_storage()
    {
        var result = await _service.UploadAsync(Command("MZ-not-a-pdf"u8.ToArray()), CancellationToken.None);

        Assert.Equal(ErrorKind.Validation, result.Error!.Kind);
        Assert.Empty(_files.Files);
        Assert.Empty(_repo.Saved);
    }

    [Fact]
    public async Task Upload_removes_the_stored_file_when_the_database_write_fails()
    {
        _repo.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UploadAsync(Command(TestData.PdfBytes), CancellationToken.None));

        Assert.Empty(_files.Files);
    }

    [Fact]
    public async Task Upload_rejects_a_title_that_is_too_long()
    {
        var result = await _service.UploadAsync(
            Command(TestData.PdfBytes, title: new string('x', Document.TitleMaxLength + 1)), CancellationToken.None);

        Assert.Equal("title", result.Error!.Field);
    }

    [Fact]
    public async Task ChangeStatus_returns_conflict_for_a_move_the_workflow_forbids()
    {
        var doc = TestData.Document();
        _repo.Saved.Add(doc);

        var result = await _service.ChangeStatusAsync(doc.Id, DocumentStatus.Reviewed, CancellationToken.None);

        Assert.Equal(ErrorKind.Conflict, result.Error!.Kind);
        Assert.Equal(DocumentStatus.Draft, doc.Status);
    }

    [Fact]
    public async Task Delete_removes_record_and_file()
    {
        var uploaded = await _service.UploadAsync(Command(TestData.PdfBytes), CancellationToken.None);

        var result = await _service.DeleteAsync(uploaded.Value!.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(_repo.Saved);
        Assert.Empty(_files.Files);
    }

    [Fact]
    public async Task Missing_documents_return_not_found()
    {
        var id = Guid.NewGuid();

        Assert.Equal(ErrorKind.NotFound, (await _service.OpenFileAsync(id, CancellationToken.None)).Error!.Kind);
        Assert.Equal(ErrorKind.NotFound, (await _service.DeleteAsync(id, CancellationToken.None)).Error!.Kind);
        Assert.Equal(ErrorKind.NotFound, (await _service.ChangeStatusAsync(id, DocumentStatus.InReview, CancellationToken.None)).Error!.Kind);
    }
}
