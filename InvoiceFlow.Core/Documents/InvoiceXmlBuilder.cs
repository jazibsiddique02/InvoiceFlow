using System.Globalization;
using System.Xml.Linq;
using InvoiceFlow.Core.Entities;

namespace InvoiceFlow.Core.Documents;

public static class UblInvoiceXmlBuilder
{
    private static readonly XNamespace Inv = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    public static string Build(Invoice invoice, SellerInfo seller)
    {
        var currency = invoice.Currency;
        var isB2B = !string.IsNullOrWhiteSpace(invoice.CustomerVatNumber);

        var document = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement(Inv + "Invoice",
                new XAttribute(XNamespace.Xmlns + "cac", Cac),
                new XAttribute(XNamespace.Xmlns + "cbc", Cbc),

                new XElement(Cbc + "ProfileID", "reporting:1.0"),
                new XElement(Cbc + "ID", invoice.InvoiceNumber),
                new XElement(Cbc + "UUID", invoice.Id),
                new XElement(Cbc + "IssueDate", invoice.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                new XElement(Cbc + "IssueTime", invoice.CreatedAt.ToString("HH:mm:ss", CultureInfo.InvariantCulture)),
                new XElement(Cbc + "InvoiceTypeCode",
                    new XAttribute("name", isB2B ? "0100000" : "0200000"), "388"),
                new XElement(Cbc + "DocumentCurrencyCode", currency),

                Party(Cac + "AccountingSupplierParty", seller.Name, seller.VatNumber),
                Party(Cac + "AccountingCustomerParty", invoice.CustomerName, invoice.CustomerVatNumber),

                new XElement(Cac + "TaxTotal", Amount("TaxAmount", invoice.VatAmount, currency)),

                new XElement(Cac + "LegalMonetaryTotal",
                    Amount("LineExtensionAmount", invoice.SubTotal, currency),
                    Amount("TaxExclusiveAmount", invoice.SubTotal, currency),
                    Amount("TaxInclusiveAmount", invoice.TotalAmount, currency),
                    Amount("PayableAmount", invoice.TotalAmount, currency)),

                invoice.Lines.Select((line, index) =>
                    new XElement(Cac + "InvoiceLine",
                        new XElement(Cbc + "ID", index + 1),
                        new XElement(Cbc + "InvoicedQuantity", new XAttribute("unitCode", "PCE"), Format(line.Quantity)),
                        Amount("LineExtensionAmount", line.LineSubTotal, currency),
                        new XElement(Cac + "TaxTotal",
                            Amount("TaxAmount", line.LineVatAmount, currency),
                            Amount("RoundingAmount", line.LineTotal, currency)),
                        new XElement(Cac + "Item",
                            new XElement(Cbc + "Name", line.Description),
                            new XElement(Cac + "ClassifiedTaxCategory",
                                new XElement(Cbc + "ID", line.VatRate > 0 ? "S" : "Z"),
                                new XElement(Cbc + "Percent", Format(line.VatRate * 100)),
                                new XElement(Cac + "TaxScheme", new XElement(Cbc + "ID", "VAT")))),
                        new XElement(Cac + "Price", Amount("PriceAmount", line.UnitPrice, currency))))));

        return document.Declaration + Environment.NewLine + document;
    }

    private static XElement Party(XName name, string partyName, string? vatNumber) =>
        new(name,
            new XElement(Cac + "Party",
                string.IsNullOrWhiteSpace(vatNumber)
                    ? null
                    : new XElement(Cac + "PartyTaxScheme",
                        new XElement(Cbc + "CompanyID", vatNumber),
                        new XElement(Cac + "TaxScheme", new XElement(Cbc + "ID", "VAT"))),
                new XElement(Cac + "PartyLegalEntity",
                    new XElement(Cbc + "RegistrationName", partyName))));

    private static XElement Amount(string name, decimal value, string currency) =>
        new(Cbc + name, new XAttribute("currencyID", currency), Format(value));

    private static string Format(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);
}