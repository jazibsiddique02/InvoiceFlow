using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Core.Entities;

namespace InvoiceFlow.Api.Mappings;

public static class InvoiceMappings
{
    // Request → Entity (used when creating)
    public static Invoice ToEntity(this CreateInvoiceRequest request) => new()
    {
        InvoiceNumber = request.InvoiceNumber.Trim(),
        CustomerName = request.CustomerName.Trim(),
        CustomerVatNumber = request.CustomerVatNumber?.Trim(),
        IssueDate = request.IssueDate,
        Currency = request.Currency.ToUpperInvariant(),
        Lines = request.Lines.Select(l => new InvoiceLine
        {
            Description = l.Description.Trim(),
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            VatRate = l.VatRate
        }).ToList()
    };

    // Entity → full Response
    public static InvoiceResponse ToResponse(this Invoice invoice) => new()
    {
        Id = invoice.Id,
        InvoiceNumber = invoice.InvoiceNumber,
        CustomerName = invoice.CustomerName,
        CustomerVatNumber = invoice.CustomerVatNumber,
        IssueDate = invoice.IssueDate,
        Currency = invoice.Currency,
        SubTotal = invoice.SubTotal,
        VatAmount = invoice.VatAmount,
        TotalAmount = invoice.TotalAmount,
        Status = invoice.Status.ToString(),
        FailureReason = invoice.FailureReason,
        CreatedAt = invoice.CreatedAt,
        ProcessedAt = invoice.ProcessedAt,
        QrCodeBase64 = invoice.QrCodeBase64,
        HasXml = invoice.XmlBlobName is not null,
        HasPdf = invoice.PdfBlobName is not null,
        Lines = invoice.Lines.Select(l => new InvoiceLineResponse
        {
            Description = l.Description,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            VatRate = l.VatRate,
            LineSubTotal = l.LineSubTotal,
            LineVatAmount = l.LineVatAmount,
            LineTotal = l.LineTotal
        }).ToList()
    };
}