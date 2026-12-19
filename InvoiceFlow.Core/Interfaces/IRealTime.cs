namespace InvoiceFlow.Core.Interfaces;

// "I can tell a user that their invoice's status changed"
public interface IInvoiceNotifier
{
    Task NotifyStatusChangedAsync(Guid userId, Guid invoiceId, string invoiceNumber, string status,
        CancellationToken ct = default);
}

// "I can give a user a ticket to connect for live updates"
public interface IRealtimeNegotiator
{
    Task<RealtimeConnectionInfo> NegotiateAsync(Guid userId, CancellationToken ct = default);
}

public record RealtimeConnectionInfo(string Url, string AccessToken);