using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Api.Extensions;
using InvoiceFlow.Api.Services;
using InvoiceFlow.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace InvoiceFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class InvoicesController(IInvoiceService invoiceService) : ControllerBase
{
   
    // POST /api/invoices
    [HttpPost]
    public async Task<ActionResult<InvoiceResponse>> Create(CreateInvoiceRequest request)
    {
        try
        {
            var invoice = await invoiceService.CreateAsync(request, User.GetUserId());
            return CreatedAtAction(nameof(GetById), new { id = invoice.Id }, invoice);
        }
        catch (DuplicateInvoiceNumberException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // GET /api/invoices   or   /api/invoices?status=Pending
    [HttpGet]
    public async Task<ActionResult<List<InvoiceSummaryResponse>>> GetAll([FromQuery] InvoiceStatus? status)
    {
        return Ok(await invoiceService.GetAllAsync(User.GetUserId(), status));
    }

    // GET /api/invoices/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceResponse>> GetById(Guid id)
    {
        var invoice = await invoiceService.GetByIdAsync(id, User.GetUserId());
        return invoice is null ? NotFound() : Ok(invoice);
    }
    // POST /api/invoices/{id}/reprocess
    [HttpPost("{id:guid}/reprocess")]
    public async Task<IActionResult> Reprocess(Guid id)
    {
        var result = await invoiceService.ReprocessAsync(id, User.GetUserId());

        return result switch
        {
            ReprocessResult.NotFound => NotFound(),
            ReprocessResult.NotAllowed => Conflict(new { message = "Only Pending or Failed invoices can be reprocessed." }),
            _ => Accepted(new { message = "Invoice queued for processing." })
        };
    }
    // GET /api/invoices/{id}/xml
    [HttpGet("{id:guid}/xml")]
    public async Task<IActionResult> DownloadXml(Guid id)
    {
        var file = await invoiceService.GetXmlAsync(id, User.GetUserId());
        return file is null ? NotFound() : File(file.Content, file.ContentType, file.FileName);
    }
    // GET /api/invoices/{id}/pdf
    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> DownloadPdf(Guid id)
    {
        var file = await invoiceService.GetPdfAsync(id, User.GetUserId());
        return file is null ? NotFound() : File(file.Content, file.ContentType, file.FileName);
    }
}