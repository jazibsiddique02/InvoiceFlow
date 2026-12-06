using System.ComponentModel.DataAnnotations;

namespace InvoiceFlow.Api.Contracts;

public class CreateInvoiceRequest
{
    [Required, MaxLength(50)]
    public string InvoiceNumber { get; set; } = "";

    [Required, MaxLength(200)]
    public string CustomerName { get; set; } = "";

    [MaxLength(20)]
    public string? CustomerVatNumber { get; set; }

    public DateTime IssueDate { get; set; }

    [Required, StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "SAR";

    [MinLength(1, ErrorMessage = "An invoice must have at least one line.")]
    public List<CreateInvoiceLineRequest> Lines { get; set; } = new();
}

public class CreateInvoiceLineRequest
{
    [Required, MaxLength(500)]
    public string Description { get; set; } = "";

    [Range(typeof(decimal), "0.0001", "1000000")]
    public decimal Quantity { get; set; }

    [Range(typeof(decimal), "0", "100000000")]
    public decimal UnitPrice { get; set; }

    [Range(typeof(decimal), "0", "1")]
    public decimal VatRate { get; set; } = 0.15m;
}