using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteDocs.Application.Abstractions;
using SiteDocs.Application.Documents;
using SiteDocs.Application.Uploads;

namespace SiteDocs.Api.Controllers;

/// <summary>
/// HTTP adapter only: bind, call one use case, map the result.
/// No business rules, no EF, no file I/O here.
/// </summary>
[ApiController]
[Authorize]
[Route("api/documents")]
public sealed class DocumentsController(IDocumentService documents, IUploadPolicy uploadPolicy) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<DocumentDto>>> List([FromQuery] DocumentListQuery query, CancellationToken ct)
        => Ok(await documents.ListAsync(query, ct));

    [HttpGet("summary")]
    public async Task<ActionResult<DocumentSummary>> Summary(CancellationToken ct)
        => Ok(await documents.GetSummaryAsync(ct));

    [HttpGet("upload-rules")]
    public ActionResult<UploadRules> GetUploadRules() => Ok(uploadPolicy.Rules);

    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload([FromForm] UploadDocumentForm form, CancellationToken ct)
    {
        await using var content = form.File.OpenReadStream();
        var command = new UploadDocumentCommand(content, form.File.FileName, form.File.Length, form.Title, form.Category);
        var result = await documents.UploadAsync(command, ct);
        return result.ToActionResult(this, dto => CreatedAtAction(nameof(Download), new { id = dto.Id }, dto));
    }

    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var result = await documents.OpenFileAsync(id, ct);
        // FileStreamResult disposes the stream. Range support: resumable downloads, PDF seeking.
        return result.ToActionResult(this, f => File(f.Content, f.ContentType, f.FileName, enableRangeProcessing: true));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, ChangeStatusRequest body, CancellationToken ct)
        => (await documents.ChangeStatusAsync(id, body.Status, ct)).ToActionResult(this, Ok);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => (await documents.DeleteAsync(id, ct)).ToActionResult(this, _ => NoContent());
}
