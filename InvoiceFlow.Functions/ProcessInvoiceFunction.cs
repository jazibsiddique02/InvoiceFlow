using System.Text;
using Azure.Messaging.ServiceBus;
using InvoiceFlow.Core.Documents;
using InvoiceFlow.Core.Entities;
using InvoiceFlow.Core.Interfaces;
using InvoiceFlow.Core.Messages;
using InvoiceFlow.Infrastructure.Data;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InvoiceFlow.Functions;

public class ProcessInvoiceFunction(
    InvoiceFlowDbContext db,
    IFileStorage storage,
    IInvoicePdfGenerator pdfGenerator,  
    SellerInfo seller,
    IInvoiceNotifier notifier,     
    ILogger<ProcessInvoiceFunction> logger)
{
    [Function(nameof(ProcessInvoiceFunction))]
    public async Task Run(
        [ServiceBusTrigger("invoices-to-process", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        CancellationToken ct)
    {
        // 1. Read the note: which invoice?
        var payload = message.Body.ToObjectFromJson<ProcessInvoiceMessage>();
        if (payload is null)
        {
            logger.LogWarning("Message {MessageId} has an empty body. Skipping.", message.MessageId);
            return;
        }

        // 2. Load the invoice with its lines
        var invoice = await db.Invoices
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == payload.InvoiceId, ct);

        if (invoice is null)
        {
            logger.LogWarning("Invoice {InvoiceId} not found. Skipping.", payload.InvoiceId);
            return;
        }

        // 3. Already done? Don't do it twice
        if (invoice.Status == InvoiceStatus.Processed)
        {
            logger.LogInformation("Invoice {InvoiceId} is already processed. Skipping.", invoice.Id);
            return;
        }

        invoice.Status = InvoiceStatus.Processing;
        await db.SaveChangesAsync(ct);
        await NotifyAsync(invoice);                              

        try
        {
            // 4. Build the documents
            var xml = UblInvoiceXmlBuilder.Build(invoice, seller);
            var qrCode = ZatcaQrCodeGenerator.Generate(seller, invoice.CreatedAt, invoice.TotalAmount, invoice.VatAmount);

            // 5. Save the XML to Blob Storage
            var xmlBlobName = $"{invoice.Id}/generated/invoice.xml";
            using (var xmlStream = new MemoryStream(Encoding.UTF8.GetBytes(xml)))
            {
                await storage.UploadAsync(xmlBlobName, xmlStream, "application/xml", ct);
            }
            // 5b. Build and save the PDF
            var pdfBytes = pdfGenerator.Generate(invoice, seller, qrCode);
            var pdfBlobName = $"{invoice.Id}/generated/invoice.pdf";
            using (var pdfStream = new MemoryStream(pdfBytes))
            {
                await storage.UploadAsync(pdfBlobName, pdfStream, "application/pdf", ct);
            }

            // 6. Mark as processed
            invoice.XmlBlobName = xmlBlobName;
            invoice.QrCodeBase64 = qrCode;
            invoice.Status = InvoiceStatus.Processed;
            invoice.ProcessedAt = DateTime.UtcNow;
            invoice.FailureReason = null;
            invoice.PdfBlobName = pdfBlobName;
            await db.SaveChangesAsync(ct);
            await NotifyAsync(invoice);

            logger.LogInformation("Invoice {InvoiceId} ({InvoiceNumber}) processed (deployed by GitHub Actions)",
                invoice.Id, invoice.InvoiceNumber);
        }
        catch (Exception ex)
        {
            // 7. Something went wrong → record WHY, so the user can see it and reprocess
            logger.LogError(ex, "Processing failed for invoice {InvoiceId}", invoice.Id);

            invoice.Status = InvoiceStatus.Failed;
            invoice.FailureReason = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
            await db.SaveChangesAsync(CancellationToken.None);
            await NotifyAsync(invoice);

        }
    }
    private async Task NotifyAsync(Invoice invoice)
    {
        try
        {
            await notifier.NotifyStatusChangedAsync(
                invoice.CreatedByUserId, invoice.Id, invoice.InvoiceNumber, invoice.Status.ToString());
        }
        catch (Exception ex)
        {
            // A live update is "nice to have". Never fail the invoice because of it.
            logger.LogWarning(ex, "Could not send live update for invoice {InvoiceId}", invoice.Id);
        }
    }
}