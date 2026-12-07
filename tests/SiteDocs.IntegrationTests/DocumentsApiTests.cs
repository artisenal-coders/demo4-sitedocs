using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SiteDocs.Application.Documents;
using SiteDocs.Application.Uploads;
using SiteDocs.Domain;

namespace SiteDocs.IntegrationTests;

/// <summary>End to end: HTTP → controller → service → EF Core → SQL Server, and the real disk.</summary>
public sealed class DocumentsApiTests(SiteDocsApiFactory factory) : IClassFixture<SiteDocsApiFactory>, IAsyncLifetime
{
    private static readonly byte[] Pdf = "%PDF-1.7\n% integration test\n"u8.ToArray();
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private HttpClient _client = null!;

    public async Task InitializeAsync() => _client = await factory.CreateSignedInClientAsync();

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    private async Task<HttpResponseMessage> UploadAsync(byte[] bytes, string fileName, DocumentCategory category = DocumentCategory.Structural)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        form.Add(new StringContent(category.ToString()), "category");
        return await _client.PostAsync("/api/documents", form);
    }

    private async Task<DocumentDto> UploadOkAsync(string fileName = "S-100 Footing Plan.pdf")
    {
        var response = await UploadAsync(Pdf, fileName);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DocumentDto>(Json))!;
    }

    [Fact]
    public async Task Upload_saves_the_file_on_disk_and_its_relative_path_in_SQL_Server()
    {
        var dto = await UploadOkAsync();

        var row = await factory.WithDbAsync(db => db.Documents.AsNoTracking().SingleAsync(d => d.Id == dto.Id));
        Assert.Matches(@"^\d{4}/\d{2}/[0-9a-f]{32}\.pdf$", row.StoragePath);
        Assert.Equal(Pdf, await File.ReadAllBytesAsync(Path.Combine(factory.StorageRoot, row.StoragePath)));
        Assert.Equal("S-100 Footing Plan", dto.Title);
        Assert.Equal([DocumentStatus.InReview], dto.AllowedNextStatuses);
    }

    [Fact]
    public async Task Download_returns_the_original_bytes_and_name()
    {
        var dto = await UploadOkAsync("A-001 Site Plan.pdf");

        var response = await _client.GetAsync($"/api/documents/{dto.Id}/file");

        response.EnsureSuccessStatusCode();
        Assert.Equal("application/pdf", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("A-001 Site Plan.pdf", response.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.Equal(Pdf, await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Upload_rejects_a_disguised_file_with_a_validation_problem()
    {
        var response = await UploadAsync("MZ fake"u8.ToArray(), "plan.pdf");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("does not match", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Status_follows_the_workflow_and_returns_409_for_an_illegal_move()
    {
        var dto = await UploadOkAsync();

        var skip = await _client.PatchAsJsonAsync($"/api/documents/{dto.Id}/status", new { status = "Reviewed" });
        var submit = await _client.PatchAsJsonAsync($"/api/documents/{dto.Id}/status", new { status = "InReview" });

        Assert.Equal(HttpStatusCode.Conflict, skip.StatusCode);
        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
        Assert.Equal(DocumentStatus.InReview, (await submit.Content.ReadFromJsonAsync<DocumentDto>(Json))!.Status);
    }

    [Fact]
    public async Task Delete_removes_the_row_and_the_file()
    {
        var dto = await UploadOkAsync();
        var path = await factory.WithDbAsync(db => db.Documents.Where(d => d.Id == dto.Id).Select(d => d.StoragePath).SingleAsync());

        var response = await _client.DeleteAsync($"/api/documents/{dto.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(File.Exists(Path.Combine(factory.StorageRoot, path)));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/documents/{dto.Id}/file")).StatusCode);
    }

    [Fact]
    public async Task List_filters_by_category_and_summary_counts_every_folder()
    {
        await UploadOkAsync("filter-me.pdf");

        var page = await _client.GetFromJsonAsync<PagedResult<DocumentDto>>("/api/documents?category=Structural&search=filter-me", Json);
        var summary = await _client.GetFromJsonAsync<DocumentSummary>("/api/documents/summary", Json);

        Assert.Contains(page!.Items, d => d.Title == "filter-me");
        Assert.All(page.Items, d => Assert.Equal(DocumentCategory.Structural, d.Category));
        Assert.Equal(Enum.GetValues<DocumentCategory>().Length, summary!.ByCategory.Count);
        Assert.True(summary.Total >= 1);
    }

    [Fact]
    public async Task Upload_rules_come_from_the_server_policy()
    {
        var rules = await _client.GetFromJsonAsync<UploadRules>("/api/documents/upload-rules", Json);

        Assert.Equal(1024 * 1024, rules!.MaxBytes);
        Assert.Contains(".pdf", rules.AllowedExtensions);
    }

    [Fact]
    public async Task Health_check_reports_the_database_as_healthy()
        => Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/healthz")).StatusCode);
}
