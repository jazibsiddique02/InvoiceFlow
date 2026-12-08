namespace InvoiceFlow.Infrastructure.Storage;

public record StorageSettings(Uri BlobEndpoint, string ContainerName);