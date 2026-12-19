using System.Xml.Linq;
using InvoiceFlow.Core.Documents;
using InvoiceFlow.Core.Entities;

namespace InvoiceFlow.Tests;

public class UblInvoiceXmlBuilderTests
{
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly SellerInfo Seller = new("InvoiceFlow Demo Trading Co.", "300000000000003");

    // A small helper so every test starts from the same invoice
    private static XDocument BuildXml(string? customerVatNumber)
    {
        var invoice = new Invoice
        {
            InvoiceNumber = "INV-TEST-001",
            CustomerName = "Test Customer",
            CustomerVatNumber = customerVatNumber,
            IssueDate = new DateTime(2026, 12, 19),
            Currency = "SAR",
            Lines =
            {
                new InvoiceLine { Description = "Item A", Quantity = 2, UnitPrice = 100m, VatRate = 0.15m },
                new InvoiceLine { Description = "Item B", Quantity = 1, UnitPrice = 50m,  VatRate = 0m }
            }
        };
        invoice.CalculateTotals();

        return XDocument.Parse(UblInvoiceXmlBuilder.Build(invoice, Seller));
    }

    [Fact]
    public void Build_B2BInvoice_IsStandardAndIncludesCustomerVat()
    {
        var xml = BuildXml(customerVatNumber: "310123456700003");

        var typeCode = xml.Descendants(Cbc + "InvoiceTypeCode").Single();
        Assert.Equal("0100000", typeCode.Attribute("name")!.Value);

        var customer = xml.Descendants(Cac + "AccountingCustomerParty").Single();
        Assert.Equal("310123456700003", customer.Descendants(Cbc + "CompanyID").Single().Value);
    }

    [Fact]
    public void Build_B2CInvoice_IsSimplifiedAndHasNoCustomerVat()
    {
        var xml = BuildXml(customerVatNumber: null);

        var typeCode = xml.Descendants(Cbc + "InvoiceTypeCode").Single();
        Assert.Equal("0200000", typeCode.Attribute("name")!.Value);

        var customer = xml.Descendants(Cac + "AccountingCustomerParty").Single();
        Assert.Empty(customer.Descendants(Cac + "PartyTaxScheme"));
    }

    [Fact]
    public void Build_WritesEveryLineAndCorrectTotals()
    {
        var xml = BuildXml(customerVatNumber: null);
        var root = xml.Root!;

        // 2 lines: 2 × 100 (15% VAT) + 1 × 50 (0% VAT) = 250 + 30 VAT = 280
        Assert.Equal(2, root.Elements(Cac + "InvoiceLine").Count());
        Assert.Equal("30.00", root.Element(Cac + "TaxTotal")!.Element(Cbc + "TaxAmount")!.Value);
        Assert.Equal("280.00", root.Descendants(Cbc + "PayableAmount").Single().Value);

        // The zero-rated line must use tax category "Z"
        var categories = root.Descendants(Cac + "ClassifiedTaxCategory")
                             .Select(c => c.Element(Cbc + "ID")!.Value)
                             .ToList();
        Assert.Equal(new[] { "S", "Z" }, categories);
    }
}