using System.Globalization;
using InvoiceFlow.Core.Documents;
using InvoiceFlow.Core.Entities;
using InvoiceFlow.Core.Interfaces;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InvoiceFlow.Infrastructure.Documents;

public class QuestPdfInvoiceGenerator : IInvoicePdfGenerator
{
    static QuestPdfInvoiceGenerator()
    {
        // Required by QuestPDF: we use the free Community license
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(Invoice invoice, SellerInfo seller, string qrCodeBase64)
    {
        var qrImage = CreateQrPng(qrCodeBase64);
        var isB2B = !string.IsNullOrWhiteSpace(invoice.CustomerVatNumber);

        string Money(decimal value) =>
            $"{value.ToString("N2", CultureInfo.InvariantCulture)} {invoice.Currency}";

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(text => text.FontSize(10));

                // ---------- TOP: title, seller and QR code ----------
                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(isB2B ? "TAX INVOICE" : "SIMPLIFIED TAX INVOICE").FontSize(18).Bold();
                        col.Item().Text($"Invoice No: {invoice.InvoiceNumber}");
                        col.Item().Text($"Issue Date: {invoice.IssueDate:yyyy-MM-dd}");
                        col.Item().PaddingTop(10).Text(seller.Name).Bold();
                        col.Item().Text($"VAT No: {seller.VatNumber}");
                    });

                    row.ConstantItem(110).Image(qrImage);
                });

                // ---------- MIDDLE: customer, lines and totals ----------
                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Item().Text("Bill To").Bold();
                    col.Item().Text(invoice.CustomerName);
                    if (isB2B)
                        col.Item().Text($"VAT No: {invoice.CustomerVatNumber}");

                    col.Item().PaddingTop(15).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(25);  // #
                            columns.RelativeColumn(4);   // Description
                            columns.RelativeColumn();    // Qty
                            columns.RelativeColumn(2);   // Unit price
                            columns.RelativeColumn();    // VAT %
                            columns.RelativeColumn(2);   // VAT
                            columns.RelativeColumn(2);   // Total
                        });

                        table.Header(header =>
                        {
                            foreach (var title in new[] { "#", "Description", "Qty", "Unit Price", "VAT %", "VAT", "Total" })
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(title).Bold();
                        });

                        var number = 1;
                        foreach (var line in invoice.Lines)
                        {
                            table.Cell().Padding(4).Text($"{number++}");
                            table.Cell().Padding(4).Text(line.Description);
                            table.Cell().Padding(4).AlignRight().Text(line.Quantity.ToString("0.##", CultureInfo.InvariantCulture));
                            table.Cell().Padding(4).AlignRight().Text(line.UnitPrice.ToString("N2", CultureInfo.InvariantCulture));
                            table.Cell().Padding(4).AlignRight().Text($"{line.VatRate * 100:0.##}%");
                            table.Cell().Padding(4).AlignRight().Text(line.LineVatAmount.ToString("N2", CultureInfo.InvariantCulture));
                            table.Cell().Padding(4).AlignRight().Text(line.LineTotal.ToString("N2", CultureInfo.InvariantCulture));
                        }
                    });

                    col.Item().PaddingTop(15).AlignRight().Width(220).Column(totals =>
                    {
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Subtotal");
                            r.RelativeItem().AlignRight().Text(Money(invoice.SubTotal));
                        });
                        totals.Item().Row(r =>
                        {
                            r.RelativeItem().Text("VAT");
                            r.RelativeItem().AlignRight().Text(Money(invoice.VatAmount));
                        });
                        totals.Item().BorderTop(1).PaddingTop(4).Row(r =>
                        {
                            r.RelativeItem().Text("Total").Bold();
                            r.RelativeItem().AlignRight().Text(Money(invoice.TotalAmount)).Bold();
                        });
                    });
                });

                // ---------- BOTTOM ----------
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Generated by InvoiceFlow • Page ");
                    text.CurrentPageNumber();
                });
            });
        }).GeneratePdf();
    }

    private static byte[] CreateQrPng(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        return new PngByteQRCode(data).GetGraphic(10);
    }
}