using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using InvoiceFlow.Core.Interfaces;

namespace InvoiceFlow.Infrastructure.Storage;

public class BlobFileStorage(BlobContainerClient container) : IFileStorage
{
    public async Task UploadAsync(string fileName, Stream content, string contentType, CancellationToken ct = default)
    {
        var blob = container.GetBlobClient(fileName);
        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, ct);
    }

    public async Task<Stream?> DownloadAsync(string fileName, CancellationToken ct = default)
    {
        var blob = container.GetBlobClient(fileName);
        if (!await blob.ExistsAsync(ct))
            return null;

        var result = await blob.DownloadStreamingAsync(cancellationToken: ct);
        return result.Value.Content;
    }

    public async Task DeleteAsync(string fileName, CancellationToken ct = default)
    {
        await container.GetBlobClient(fileName).DeleteIfExistsAsync(cancellationToken: ct);
    }
}