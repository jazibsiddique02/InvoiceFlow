namespace InvoiceFlow.Infrastructure.Messaging;

public record ServiceBusSettings(string FullyQualifiedNamespace, string QueueName);