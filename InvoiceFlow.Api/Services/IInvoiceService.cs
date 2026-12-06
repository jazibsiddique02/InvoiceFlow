using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Core.Entities;

public interface IInvoiceService
{
    Task<InvoiceResponse> CreateAsync(CreateInvoiceRequest request, Guid userId);
    Task<List<InvoiceSummaryResponse>> GetAllAsync(Guid userId, InvoiceStatus? status);
    Task<InvoiceResponse?> GetByIdAsync(Guid id, Guid userId);
}