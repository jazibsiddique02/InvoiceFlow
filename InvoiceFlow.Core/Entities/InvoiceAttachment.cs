namespace InvoiceFlow.Core.Entities;

public class InvoiceAttachment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InvoiceId { get; set; }

    public string FileName { get; set; } = "";     // original name, e.g. "PO-5521.pdf"
    public string BlobName { get; set; } = "";     // where it's stored in Blob Storage
    public string ContentType { get; set; } = "";  // e.g. "application/pdf"
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Invoice Invoice { get; set; } = null!;
}