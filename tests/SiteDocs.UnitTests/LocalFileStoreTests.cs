using System.Security.Cryptography;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using SiteDocs.Infrastructure.Storage;

namespace SiteDocs.UnitTests;

public sealed class LocalFileStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "sitedocs-tests", Guid.NewGuid().ToString("N"));
    private readonly LocalFileStore _store;

    public LocalFileStoreTests()
    {
        var env = new TestHostEnvironment { ContentRootPath = Path.GetTempPath() };
        _store = new LocalFileStore(Options.Create(new StorageOptions { RootPath = _root }), env,
            new FakeTimeProvider(TestData.Now));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task Save_writes_under_year_and_month_and_returns_a_relative_path_and_hash()
    {
        var file = await _store.SaveAsync(new MemoryStream(TestData.PdfBytes), ".pdf", CancellationToken.None);

        Assert.Matches(@"^2026/12/[0-9a-f]{32}\.pdf$", file.StoragePath);
        Assert.Equal(TestData.PdfBytes.Length, file.SizeBytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(TestData.PdfBytes)), file.Sha256);
        Assert.Equal(TestData.PdfBytes, await File.ReadAllBytesAsync(Path.Combine(_root, file.StoragePath)));
    }

    [Fact]
    public async Task OpenRead_and_Delete_round_trip()
    {
        var file = await _store.SaveAsync(new MemoryStream(TestData.PdfBytes), ".pdf", CancellationToken.None);

        await using (var stream = _store.OpenRead(file.StoragePath)) Assert.NotNull(stream);
        _store.Delete(file.StoragePath);

        Assert.Null(_store.OpenRead(file.StoragePath));
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("2026/../../outside.txt")]
    [InlineData("/etc/passwd")]
    public void Resolve_blocks_path_traversal(string path)
        => Assert.Throws<ArgumentException>(() => _store.Resolve(path));

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "SiteDocs.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
