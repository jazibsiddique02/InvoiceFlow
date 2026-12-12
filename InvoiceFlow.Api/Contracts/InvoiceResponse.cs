namespace InvoiceFlow.Api.Contracts;

public class InvoiceResponse
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string? CustomerVatNumber { get; set; }
    public DateTime IssueDate { get; set; }
    public string Currency { get; set; } = "";
    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "";
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? QrCodeBase64 { get; set; }
    public bool HasXml { get; set; }
    public bool HasPdf { get; set; }
    public List<InvoiceLineResponse> Lines { get; set; } = new();
}

public class InvoiceLineResponse
{
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; }
    public decimal LineSubTotal { get; set; }
    public decimal LineVatAmount { get; set; }
    public decimal LineTotal { get; set; }
}

public class InvoiceSummaryResponse
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public DateTime IssueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "";
    public string Status { get; set; } = "";
}