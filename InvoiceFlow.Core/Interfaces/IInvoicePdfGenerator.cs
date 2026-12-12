using InvoiceFlow.Core.Documents;
using InvoiceFlow.Core.Entities;

namespace InvoiceFlow.Core.Interfaces;

public interface IInvoicePdfGenerator
{
    byte[] Generate(Invoice invoice, SellerInfo seller, string qrCodeBase64);
}