using System.ComponentModel.DataAnnotations;

namespace SiteDocs.Application.Uploads;

public sealed class UploadOptions
{
    public const string Section = "Uploads";

    [Range(1, 200L * 1024 * 1024)]
    public long MaxBytes { get; set; } = 25L * 1024 * 1024;
}
