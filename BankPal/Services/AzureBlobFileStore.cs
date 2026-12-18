using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace BankPal.Services;

/// <summary>
/// Stores KYC files in a private Azure Blob Storage container. Files are never linked to directly:
/// downloads go through the app's authorised /api/files/download endpoint, which checks ownership,
/// writes the audit log and then streams the blob.
/// Files saved earlier on local disk (before Blob Storage was configured) are still readable.
/// </summary>
public class AzureBlobFileStore(IConfiguration config, LocalFileStore legacyLocalStore) : IFileStore
{
    private readonly BlobContainerClient _container = new BlobServiceClient(config["AzureBlobStorage:ConnectionString"])
        .GetBlobContainerClient(config["AzureBlobStorage:ContainerName"] ?? "kyc-documents");

    public async Task<string> SaveAsync(string containerName, string fileName, Stream content, string contentType)
    {
        await _container.CreateIfNotExistsAsync(PublicAccessType.None);
        var storageKey = $"{containerName}/{Guid.NewGuid():N}_{SanitizeFileName(fileName)}";
        await _container.GetBlobClient(storageKey).UploadAsync(content,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } });
        return storageKey;
    }

    public async Task<Stream?> GetAsync(string containerName, string storageKey)
    {
        var blob = _container.GetBlobClient(storageKey);
        if (await blob.ExistsAsync())
            return (await blob.DownloadStreamingAsync()).Value.Content;

        // Uploaded before Blob Storage was switched on.
        return await legacyLocalStore.GetAsync(containerName, storageKey);
    }

    public Task<string> GetDownloadUrlAsync(string containerName, string storageKey, TimeSpan expiry)
        => Task.FromResult($"/api/files/download?key={Uri.EscapeDataString(storageKey)}");

    public async Task DeleteAsync(string containerName, string storageKey)
    {
        await _container.GetBlobClient(storageKey).DeleteIfExistsAsync();
        await legacyLocalStore.DeleteAsync(containerName, storageKey);
    }

    private static string SanitizeFileName(string fileName)
    {
        fileName = Path.GetFileName(fileName);
        return string.Concat(fileName.Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_'));
    }
}
