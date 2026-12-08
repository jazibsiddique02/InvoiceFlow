namespace InvoiceFlow.Core.Entities;

public class Invoice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string InvoiceNumber { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string? CustomerVatNumber { get; set; }
    public DateTime IssueDate { get; set; }
    public string Currency { get; set; } = "SAR";

    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Pending;
    public string? FailureReason { get; set; }

    public string? XmlBlobName { get; set; }
    public string? PdfBlobName { get; set; }
    public string? QrCodeBase64 { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public List<InvoiceAttachment> Attachments { get; set; } = new();
    public List<InvoiceLine> Lines { get; set; } = new();




    public void CalculateTotals()
    {
        foreach (var line in Lines)
            line.CalculateAmounts();

        SubTotal = Lines.Sum(l => l.LineSubTotal);
        VatAmount = Lines.Sum(l => l.LineVatAmount);
        TotalAmount = SubTotal + VatAmount;
    }
}