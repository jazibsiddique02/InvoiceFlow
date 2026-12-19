using Azure.Core;
using InvoiceFlow.Core.Interfaces;
using Microsoft.Azure.SignalR;
using Microsoft.Azure.SignalR.Management;

namespace InvoiceFlow.Infrastructure.Realtime;

public class SignalRRealtimeService : IInvoiceNotifier, IRealtimeNegotiator
{
    private readonly Lazy<Task<ServiceHubContext>> _hub;

    public SignalRRealtimeService(SignalRSettings settings, TokenCredential credential)
    {
        var serviceManager = new ServiceManagerBuilder()
            .WithOptions(options =>
            {
                // Connect with an ID card (Managed Identity / your login), not a key
                options.ServiceEndpoints = new[] { new ServiceEndpoint(settings.Endpoint, credential) };
                options.ServiceTransportType = ServiceTransportType.Transient;
            })
            .BuildServiceManager();

        // Create the hub connection only once, the first time it's needed
        _hub = new Lazy<Task<ServiceHubContext>>(() =>
            serviceManager.CreateHubContextAsync(settings.HubName, CancellationToken.None));
    }

    public async Task NotifyStatusChangedAsync(Guid userId, Guid invoiceId, string invoiceNumber, string status,
        CancellationToken ct = default)
    {
        var hub = await _hub.Value;
        await hub.Clients.User(userId.ToString()).SendCoreAsync(
            "invoiceStatusChanged",
            new object[] { invoiceId.ToString(), invoiceNumber, status },
            ct);
    }

    public async Task<RealtimeConnectionInfo> NegotiateAsync(Guid userId, CancellationToken ct = default)
    {
        var hub = await _hub.Value;
        var response = await hub.NegotiateAsync(new NegotiationOptions { UserId = userId.ToString() }, ct);
        return new RealtimeConnectionInfo(response.Url!, response.AccessToken!);
    }
}