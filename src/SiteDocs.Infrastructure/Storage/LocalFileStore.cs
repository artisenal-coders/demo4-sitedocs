using System.Buffers;
using System.Security.Cryptography;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SiteDocs.Application.Abstractions;
using SiteDocs.Domain;

namespace SiteDocs.Infrastructure.Storage;

/// <summary>
/// Stores files on local disk as {root}/yyyy/MM/{guid}{ext}. The DB keeps the relative path.
/// Streams in fixed-size chunks: memory use stays flat whatever the file size.
/// </summary>
internal sealed class LocalFileStore : IFileStore
{
    private const int BufferSize = 81920; // below the 85 KB large-object-heap threshold
    private readonly string _root;
    private readonly TimeProvider _clock;

    public LocalFileStore(IOptions<StorageOptions> options, IHostEnvironment env, TimeProvider clock)
    {
        _root = Path.GetFullPath(Path.Combine(env.ContentRootPath, options.Value.RootPath));
        _clock = clock;
        Directory.CreateDirectory(_root);
    }

    public async Task<FileReference> SaveAsync(Stream content, string extension, CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var storagePath = $"{now:yyyy}/{now:MM}/{Guid.NewGuid():N}{extension}";
        var finalPath = Resolve(storagePath);
        var tempPath = finalPath + ".part";
        Directory.CreateDirectory(Path.GetDirectoryName(finalPath)!);

        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        try
        {
            long total = 0;
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var output = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write,
                             FileShare.None, BufferSize, FileOptions.Asynchronous))
            {
                int read;
                while ((read = await content.ReadAsync(buffer.AsMemory(0, BufferSize), ct)) > 0)
                {
                    sha.AppendData(buffer, 0, read);
                    await output.WriteAsync(buffer.AsMemory(0, read), ct);
                    total += read;
                }
            }

            File.Move(tempPath, finalPath); // atomic on one filesystem: readers never see half a file
            return new FileReference(storagePath, total, Convert.ToHexStringLower(sha.GetHashAndReset()));
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    public Stream? OpenRead(string storagePath)
    {
        var path = Resolve(storagePath);
        if (!File.Exists(path)) return null;
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
    }

    public void Delete(string storagePath) => TryDelete(Resolve(storagePath));

    /// <summary>Maps a stored relative path to disk. Rejects anything that escapes the root (path traversal).</summary>
    internal string Resolve(string storagePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);
        if (Path.IsPathRooted(storagePath))
            throw new ArgumentException("Storage path must be relative.", nameof(storagePath));

        var full = Path.GetFullPath(Path.Combine(_root, storagePath));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException("Storage path escapes the storage root.", nameof(storagePath));
        return full;
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { /* best effort; an orphan file is harmless */ }
    }
}
