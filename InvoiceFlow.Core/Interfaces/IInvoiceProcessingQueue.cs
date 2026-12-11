namespace InvoiceFlow.Core.Interfaces;

public interface IInvoiceProcessingQueue
{
    Task EnqueueAsync(Guid invoiceId, CancellationToken ct = default);
}