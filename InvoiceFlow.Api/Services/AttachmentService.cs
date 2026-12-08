using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Core.Entities;
using InvoiceFlow.Core.Interfaces;
using InvoiceFlow.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InvoiceFlow.Api.Services;

public record DownloadedFile(Stream Content, string ContentType, string FileName);

public class InvalidAttachmentException(string message) : Exception(message);

public interface IAttachmentService
{
    Task<AttachmentResponse?> UploadAsync(Guid invoiceId, Guid userId, IFormFile file);
    Task<List<AttachmentResponse>?> ListAsync(Guid invoiceId, Guid userId);
    Task<DownloadedFile?> DownloadAsync(Guid invoiceId, Guid attachmentId, Guid userId);
    Task<bool> DeleteAsync(Guid invoiceId, Guid attachmentId, Guid userId);
}

public class AttachmentService(
    InvoiceFlowDbContext db,
    IFileStorage storage,
    ILogger<AttachmentService> logger) : IAttachmentService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    // Allowed file types: extension → content type
    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg"
    };

    public async Task<AttachmentResponse?> UploadAsync(Guid invoiceId, Guid userId, IFormFile file)
    {
        // 1. Is this the user's invoice?
        if (!await UserOwnsInvoice(invoiceId, userId))
            return null;

        // 2. Check the file
        if (file.Length == 0)
            throw new InvalidAttachmentException("The file is empty.");
        if (file.Length > MaxFileSizeBytes)
            throw new InvalidAttachmentException("The file is larger than 5 MB.");

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedTypes.TryGetValue(extension, out var contentType))
            throw new InvalidAttachmentException("Only PDF, PNG and JPG files are allowed.");

        // 3. Prepare the record. Blob name = invoiceId/attachmentId.ext (never the user's file name)
        var attachment = new InvoiceAttachment
        {
            InvoiceId = invoiceId,
            FileName = Path.GetFileName(file.FileName),
            ContentType = contentType,
            SizeBytes = file.Length
        };
        attachment.BlobName = $"{invoiceId}/{attachment.Id}{extension.ToLowerInvariant()}";

        // 4. Upload the file, then save the record
        await using (var stream = file.OpenReadStream())
        {
            await storage.UploadAsync(attachment.BlobName, stream, contentType);
        }

        try
        {
            db.InvoiceAttachments.Add(attachment);
            await db.SaveChangesAsync();
        }
        catch
        {
            // Saving the record failed → remove the uploaded file so nothing is left behind
            await storage.DeleteAsync(attachment.BlobName);
            throw;
        }

        logger.LogInformation("Uploaded attachment {AttachmentId} to invoice {InvoiceId} ({Size} bytes)",
            attachment.Id, invoiceId, attachment.SizeBytes);

        return ToResponse(attachment);
    }

    public async Task<List<AttachmentResponse>?> ListAsync(Guid invoiceId, Guid userId)
    {
        if (!await UserOwnsInvoice(invoiceId, userId))
            return null;

        return await db.InvoiceAttachments
            .AsNoTracking()
            .Where(a => a.InvoiceId == invoiceId)
            .OrderBy(a => a.UploadedAt)
            .Select(a => ToResponse(a))
            .ToListAsync();
    }

    public async Task<DownloadedFile?> DownloadAsync(Guid invoiceId, Guid attachmentId, Guid userId)
    {
        var attachment = await FindUserAttachment(invoiceId, attachmentId, userId);
        if (attachment is null)
            return null;

        var stream = await storage.DownloadAsync(attachment.BlobName);
        return stream is null ? null : new DownloadedFile(stream, attachment.ContentType, attachment.FileName);
    }

    public async Task<bool> DeleteAsync(Guid invoiceId, Guid attachmentId, Guid userId)
    {
        var attachment = await FindUserAttachment(invoiceId, attachmentId, userId);
        if (attachment is null)
            return false;

        await storage.DeleteAsync(attachment.BlobName);
        db.InvoiceAttachments.Remove(attachment);
        await db.SaveChangesAsync();
        return true;
    }

    // ---------- helpers ----------

    private Task<bool> UserOwnsInvoice(Guid invoiceId, Guid userId) =>
        db.Invoices.AnyAsync(i => i.Id == invoiceId && i.CreatedByUserId == userId);

    private Task<InvoiceAttachment?> FindUserAttachment(Guid invoiceId, Guid attachmentId, Guid userId) =>
        db.InvoiceAttachments.FirstOrDefaultAsync(a =>
            a.Id == attachmentId &&
            a.InvoiceId == invoiceId &&
            a.Invoice.CreatedByUserId == userId);

    private static AttachmentResponse ToResponse(InvoiceAttachment a) => new()
    {
        Id = a.Id,
        FileName = a.FileName,
        ContentType = a.ContentType,
        SizeBytes = a.SizeBytes,
        UploadedAt = a.UploadedAt
    };
}