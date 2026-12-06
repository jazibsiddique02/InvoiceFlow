using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Api.Mappings;
using InvoiceFlow.Core.Entities;
using InvoiceFlow.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace InvoiceFlow.Api.Services;

public class InvoiceService(InvoiceFlowDbContext db, ILogger<InvoiceService> logger) : IInvoiceService
{
    public async Task<InvoiceResponse> CreateAsync(CreateInvoiceRequest request, Guid userId)
    {
        var invoiceNumber = request.InvoiceNumber.Trim();

        // 1. Friendly check: is this number already used?
        if (await db.Invoices.AnyAsync(i => i.InvoiceNumber == invoiceNumber))
            throw new DuplicateInvoiceNumberException(invoiceNumber);

        // 2. Convert request → entity, and let the SERVER calculate totals
        var invoice = request.ToEntity();
        invoice.CreatedByUserId = userId;
        invoice.CalculateTotals();

        // 3. Save
        db.Invoices.Add(invoice);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // 4. Safety net: two requests at the same moment → the unique index blocked one
            throw new DuplicateInvoiceNumberException(invoiceNumber);
        }

        logger.LogInformation("Created invoice {InvoiceNumber} ({InvoiceId}) total {Total} {Currency}",
            invoice.InvoiceNumber, invoice.Id, invoice.TotalAmount, invoice.Currency);

        return invoice.ToResponse();
    }

    public async Task<List<InvoiceSummaryResponse>> GetAllAsync(Guid userId, InvoiceStatus? status)
    {
        var query = db.Invoices.AsNoTracking().Where(i => i.CreatedByUserId == userId);

        if (status is not null)
            query = query.Where(i => i.Status == status);

        return await query
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new InvoiceSummaryResponse
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                CustomerName = i.CustomerName,
                IssueDate = i.IssueDate,
                TotalAmount = i.TotalAmount,
                Currency = i.Currency,
                Status = i.Status.ToString()
            })
            .ToListAsync();
    }

    public async Task<InvoiceResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var invoice = await db.Invoices
            .AsNoTracking()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == id && i.CreatedByUserId == userId);
        return invoice?.ToResponse();
    }
}