namespace InvoiceFlow.Api.Services;

public class DuplicateInvoiceNumberException(string invoiceNumber)
    : Exception($"An invoice with number '{invoiceNumber}' already exists.");