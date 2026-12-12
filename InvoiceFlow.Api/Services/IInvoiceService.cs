using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Api.Services;
using InvoiceFlow.Core.Entities;

public interface IInvoiceService
{
    Task<InvoiceResponse> CreateAsync(CreateInvoiceRequest request, Guid userId);
    Task<List<InvoiceSummaryResponse>> GetAllAsync(Guid userId, InvoiceStatus? status);
    Task<InvoiceResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<ReprocessResult> ReprocessAsync(Guid id, Guid userId);
    Task<DownloadedFile?> GetXmlAsync(Guid id, Guid userId);
    Task<DownloadedFile?> GetPdfAsync(Guid id, Guid userId);
}
public enum ReprocessResult { NotFound, NotAllowed, Queued }