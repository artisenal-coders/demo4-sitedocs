using System.Security.Cryptography;
using SiteDocs.Application.Abstractions;
using SiteDocs.Domain;

namespace SiteDocs.UnitTests.Fakes;

public sealed class InMemoryFileStore : IFileStore
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public async Task<FileReference> SaveAsync(Stream content, string extension, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        var path = $"test/{Guid.NewGuid():N}{extension}";
        Files[path] = bytes;
        return new FileReference(path, bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    public Stream? OpenRead(string storagePath)
        => Files.TryGetValue(storagePath, out var bytes) ? new MemoryStream(bytes, writable: false) : null;

    public void Delete(string storagePath) => Files.Remove(storagePath);
}
