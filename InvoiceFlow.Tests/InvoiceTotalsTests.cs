using InvoiceFlow.Core.Entities;

namespace InvoiceFlow.Tests;

public class InvoiceTotalsTests
{
    [Fact]
    public void CalculateTotals_WithSeveralLines_AddsUpSubtotalVatAndTotal()
    {
        // Arrange
        var invoice = new Invoice
        {
            Lines =
            {
                new InvoiceLine { Description = "Laptop",       Quantity = 2, UnitPrice = 4250.00m, VatRate = 0.15m },
                new InvoiceLine { Description = "Mouse",        Quantity = 5, UnitPrice = 45.50m,   VatRate = 0.15m },
                new InvoiceLine { Description = "Installation", Quantity = 1, UnitPrice = 350.00m,  VatRate = 0.15m }
            }
        };

        // Act
        invoice.CalculateTotals();

        // Assert
        Assert.Equal(9077.50m, invoice.SubTotal);
        Assert.Equal(1361.63m, invoice.VatAmount);
        Assert.Equal(10439.13m, invoice.TotalAmount);
    }

    [Theory]
    [InlineData(5, 45.50, 0.15, 227.50, 34.13)]   // 34.125   → 34.13 (half rounds UP, away from zero)
    [InlineData(1, 799.99, 0.15, 799.99, 120.00)]  // 119.9985 → 120.00
    [InlineData(3, 60.00, 0, 180.00, 0.00)]    // zero-rated item → no VAT
    public void CalculateAmounts_RoundsVatToTwoDecimals(
        double quantity, double unitPrice, double vatRate, double expectedSubTotal, double expectedVat)
    {
        // Arrange
        var line = new InvoiceLine
        {
            Description = "Test",
            Quantity = (decimal)quantity,
            UnitPrice = (decimal)unitPrice,
            VatRate = (decimal)vatRate
        };

        // Act
        line.CalculateAmounts();

        // Assert
        Assert.Equal((decimal)expectedSubTotal, line.LineSubTotal);
        Assert.Equal((decimal)expectedVat, line.LineVatAmount);
        Assert.Equal(line.LineSubTotal + line.LineVatAmount, line.LineTotal);
    }

    [Fact]
    public void CalculateTotals_WithNoLines_IsZero()
    {
        var invoice = new Invoice();

        invoice.CalculateTotals();

        Assert.Equal(0m, invoice.TotalAmount);
    }
}