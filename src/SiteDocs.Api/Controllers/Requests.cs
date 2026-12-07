using System.ComponentModel.DataAnnotations;
using SiteDocs.Domain;

namespace SiteDocs.Api.Controllers;

/// <summary>HTTP shape of an upload. The controller adapts it to UploadDocumentCommand.</summary>
public sealed class UploadDocumentForm
{
    [Required] public IFormFile File { get; set; } = null!;

    [StringLength(Document.TitleMaxLength)]
    public string? Title { get; set; }

    [EnumDataType(typeof(DocumentCategory))]
    public DocumentCategory Category { get; set; } = DocumentCategory.Other;
}

// Attribute on the constructor parameter, not [property:]: MVC validates record parameters.
public sealed record ChangeStatusRequest([EnumDataType(typeof(DocumentStatus))] DocumentStatus Status);

public sealed record LoginRequest(
    [Required, StringLength(100)] string Username,
    [Required, StringLength(200)] string Password);

public sealed record SessionDto(string Username);
