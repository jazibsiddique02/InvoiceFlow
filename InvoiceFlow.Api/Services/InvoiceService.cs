using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Api.Mappings;
using InvoiceFlow.Core.Entities;
using InvoiceFlow.Core.Interfaces;
using InvoiceFlow.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client.Extensions.Msal;

namespace InvoiceFlow.Api.Services;

public class InvoiceService(InvoiceFlowDbContext db, ILogger<InvoiceService> logger,IInvoiceProcessingQueue queue,IFileStorage storage) : IInvoiceService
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
        await TryEnqueueAsync(invoice.Id);

        return invoice.ToResponse();
    }
    private async Task TryEnqueueAsync(Guid invoiceId)
    {
        try
        {
            await queue.EnqueueAsync(invoiceId);
            logger.LogInformation("Invoice {InvoiceId} sent for processing", invoiceId);
        }
        catch (Exception ex)
        {
            // The invoice is already saved. Don't fail the request — it stays "Pending"
            // and the user can retry with the reprocess endpoint.
            logger.LogError(ex, "Could not queue invoice {InvoiceId}. It stays Pending.", invoiceId);
        }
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
    public async Task<ReprocessResult> ReprocessAsync(Guid id, Guid userId)
    {
        var invoice = await db.Invoices.FirstOrDefaultAsync(i => i.Id == id && i.CreatedByUserId == userId);
        if (invoice is null)
            return ReprocessResult.NotFound;

        // Only invoices that are stuck (Pending) or Failed can be sent again
        if (invoice.Status is not (InvoiceStatus.Pending or InvoiceStatus.Failed))
            return ReprocessResult.NotAllowed;

        invoice.Status = InvoiceStatus.Pending;
        invoice.FailureReason = null;
        await db.SaveChangesAsync();

        await queue.EnqueueAsync(invoice.Id);
        logger.LogInformation("Invoice {InvoiceId} re-queued for processing", invoice.Id);
        return ReprocessResult.Queued;
    }
    public Task<DownloadedFile?> GetXmlAsync(Guid id, Guid userId) =>
    GetGeneratedFileAsync(id, userId, i => i.XmlBlobName, "application/xml", "xml");

    public Task<DownloadedFile?> GetPdfAsync(Guid id, Guid userId) =>
        GetGeneratedFileAsync(id, userId, i => i.PdfBlobName, "application/pdf", "pdf");

    private async Task<DownloadedFile?> GetGeneratedFileAsync(
        Guid id, Guid userId, Func<Invoice, string?> blobNameOf, string contentType, string extension)
    {
        var invoice = await db.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id && i.CreatedByUserId == userId);

        var blobName = invoice is null ? null : blobNameOf(invoice);
        if (blobName is null)
            return null;

        var stream = await storage.DownloadAsync(blobName);
        return stream is null
            ? null
            : new DownloadedFile(stream, contentType, $"{invoice!.InvoiceNumber}.{extension}");
    }
}