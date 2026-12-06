using System.ComponentModel.DataAnnotations;

namespace SiteDocs.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string Section = "Storage";

    /// <summary>Absolute, or relative to the app content root. On the VPS: a bind mount.</summary>
    [Required] public string RootPath { get; set; } = "data/uploads";
}
