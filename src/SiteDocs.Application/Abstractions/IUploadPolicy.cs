using SiteDocs.Application.Common;
using SiteDocs.Application.Uploads;

namespace SiteDocs.Application.Abstractions;

public interface IUploadPolicy
{
    /// <summary>Bytes needed from the start of the file to check its signature.</summary>
    int HeaderLength { get; }

    long MaxBytes { get; }

    /// <summary>The rules, for clients to pre-check files. Same source as the server check (DRY).</summary>
    UploadRules Rules { get; }

    Result<FileType> Check(string fileName, long length, ReadOnlySpan<byte> header);
}
