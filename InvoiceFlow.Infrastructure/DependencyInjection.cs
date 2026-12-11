using Azure.Core;
using Azure.Messaging.ServiceBus;
using Azure.Storage.Blobs;
using InvoiceFlow.Core.Interfaces;
using InvoiceFlow.Infrastructure.Data;
using InvoiceFlow.Infrastructure.Messaging;
using InvoiceFlow.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client.Extensions.Msal;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace InvoiceFlow.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services,string connectionString,
        StorageSettings storage,
        ServiceBusSettings serviceBus,
        TokenCredential credential)
        {
            services.AddDbContext<InvoiceFlowDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure()));
            // Blob Storage (one shared client, logs in with the given ID card)
            services.AddSingleton(_ =>
                new BlobServiceClient(storage.BlobEndpoint, credential)
                    .GetBlobContainerClient(storage.ContainerName));

            services.AddSingleton<IFileStorage, BlobFileStorage>();
            // Service Bus (one shared client + one sender for queue)
            services.AddSingleton(_ => new ServiceBusClient(serviceBus.FullyQualifiedNamespace, credential));
            services.AddSingleton(sp => sp.GetRequiredService<ServiceBusClient>().CreateSender(serviceBus.QueueName));
            services.AddSingleton<IInvoiceProcessingQueue, ServiceBusInvoiceQueue>();
            return services;
        }
    }
}
