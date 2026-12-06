using InvoiceFlow.Api.Contracts;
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
    // Read the user's Id from the token
    private Guid CurrentUserId => Guid.Parse(
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
    // POST /api/invoices
    [HttpPost]
    public async Task<ActionResult<InvoiceResponse>> Create(CreateInvoiceRequest request)
    {
        try
        {
            var invoice = await invoiceService.CreateAsync(request, CurrentUserId);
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
        return Ok(await invoiceService.GetAllAsync(CurrentUserId, status));
    }

    // GET /api/invoices/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceResponse>> GetById(Guid id)
    {
        var invoice = await invoiceService.GetByIdAsync(id, CurrentUserId);
        return invoice is null ? NotFound() : Ok(invoice);
    }
}