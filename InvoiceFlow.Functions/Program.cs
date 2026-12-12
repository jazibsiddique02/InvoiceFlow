using Azure.Core;
using Azure.Identity;
using Azure.Monitor.OpenTelemetry.Exporter;
using InvoiceFlow.Core.Documents;
using InvoiceFlow.Infrastructure.Messaging;
using InvoiceFlow.Infrastructure.Storage;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using InvoiceFlow.Infrastructure;
var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}
TokenCredential credential = builder.Environment.IsDevelopment()
    ? new VisualStudioCredential(new VisualStudioCredentialOptions
    {
        TenantId = builder.Configuration["Azure:TenantId"]
    })
    : new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);

builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("DefaultConnection")!,
    new StorageSettings(
        new Uri(builder.Configuration["Storage:BlobEndpoint"]!),
        builder.Configuration["Storage:ContainerName"]!),
    new ServiceBusSettings(
        builder.Configuration["ServiceBus:FullyQualifiedNamespace"]!,
        builder.Configuration["ServiceBus:QueueName"]!),
    credential);

builder.Services.AddSingleton(new SellerInfo(
    builder.Configuration["Seller:Name"]!,
    builder.Configuration["Seller:VatNumber"]!));

builder.Build().Run();
