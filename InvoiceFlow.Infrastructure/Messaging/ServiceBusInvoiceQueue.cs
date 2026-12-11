using Azure.Messaging.ServiceBus;
using InvoiceFlow.Core.Interfaces;
using InvoiceFlow.Core.Messages;

namespace InvoiceFlow.Infrastructure.Messaging;

public class ServiceBusInvoiceQueue(ServiceBusSender sender) : IInvoiceProcessingQueue
{
    public async Task EnqueueAsync(Guid invoiceId, CancellationToken ct = default)
    {
        var message = new ServiceBusMessage(BinaryData.FromObjectAsJson(new ProcessInvoiceMessage(invoiceId)))
        {
            MessageId = invoiceId.ToString(),
            ContentType = "application/json",
            Subject = "ProcessInvoice"
        };

        await sender.SendMessageAsync(message, ct);
    }
}