namespace InvoiceFlow.Core.Entities;

public class InvoiceLine
{
    public int Id { get; set; }
    public Guid InvoiceId { get; set; }

    public string Description { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; } = 0.15m;

    public decimal LineSubTotal { get; set; }
    public decimal LineVatAmount { get; set; }
    public decimal LineTotal { get; set; }

    public Invoice Invoice { get; set; } = null!;


    public void CalculateAmounts()
    {
        LineSubTotal = Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
        LineVatAmount = Math.Round(LineSubTotal * VatRate, 2, MidpointRounding.AwayFromZero);
        LineTotal = LineSubTotal + LineVatAmount;
    }
}