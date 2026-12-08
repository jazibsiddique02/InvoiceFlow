using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Api.Extensions;
using InvoiceFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/invoices/{invoiceId:guid}/attachments")]
public class InvoiceAttachmentsController(IAttachmentService attachments) : ControllerBase
{
    // POST /api/invoices/{invoiceId}/attachments
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<AttachmentResponse>> Upload(Guid invoiceId, IFormFile file)
    {
        try
        {
            var result = await attachments.UploadAsync(invoiceId, User.GetUserId(), file);
            return result is null
                ? NotFound()
                : CreatedAtAction(nameof(Download), new { invoiceId, attachmentId = result.Id }, result);
        }
        catch (InvalidAttachmentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET /api/invoices/{invoiceId}/attachments
    [HttpGet]
    public async Task<ActionResult<List<AttachmentResponse>>> List(Guid invoiceId)
    {
        var result = await attachments.ListAsync(invoiceId, User.GetUserId());
        return result is null ? NotFound() : Ok(result);
    }

    // GET /api/invoices/{invoiceId}/attachments/{attachmentId}
    [HttpGet("{attachmentId:guid}")]
    public async Task<IActionResult> Download(Guid invoiceId, Guid attachmentId)
    {
        var file = await attachments.DownloadAsync(invoiceId, attachmentId, User.GetUserId());
        return file is null ? NotFound() : File(file.Content, file.ContentType, file.FileName);
    }

    // DELETE /api/invoices/{invoiceId}/attachments/{attachmentId}
    [HttpDelete("{attachmentId:guid}")]
    public async Task<IActionResult> Delete(Guid invoiceId, Guid attachmentId)
    {
        var deleted = await attachments.DeleteAsync(invoiceId, attachmentId, User.GetUserId());
        return deleted ? NoContent() : NotFound();
    }
}