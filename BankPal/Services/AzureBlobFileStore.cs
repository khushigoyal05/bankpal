using Azure.Storage.Blobs;
using Azure.Storage.Sas;

namespace BankPal.Services;

public class AzureBlobFileStore(IConfiguration config) : IFileStore
{
    private BlobServiceClient CreateClient() =>
        new(config["AzureBlobStorage:ConnectionString"]);

    private string ContainerName => config["AzureBlobStorage:ContainerName"] ?? "kyc-documents";

    public async Task<string> SaveAsync(string containerName, string fileName, Stream content, string contentType)
    {
        var client = CreateClient();
        var container = client.GetBlobContainerClient(ContainerName);
        await container.CreateIfNotExistsAsync();
        var storageKey = $"{containerName}/{Guid.NewGuid():N}_{SanitizeFileName(fileName)}";
        var blob = container.GetBlobClient(storageKey);
        await blob.UploadAsync(content, overwrite: true);
        return storageKey;
    }

    public async Task<Stream?> GetAsync(string containerName, string storageKey)
    {
        var container = CreateClient().GetBlobContainerClient(ContainerName);
        var blob = container.GetBlobClient(storageKey);
        if (!await blob.ExistsAsync()) return null;
        var response = await blob.DownloadAsync();
        return response.Value.Content;
    }

    public async Task<string> GetDownloadUrlAsync(string containerName, string storageKey, TimeSpan expiry)
    {
        var container = CreateClient().GetBlobContainerClient(ContainerName);
        var blob = container.GetBlobClient(storageKey);
        var sasUri = blob.GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow.Add(expiry));
        return sasUri.ToString();
    }

    public async Task DeleteAsync(string containerName, string storageKey)
    {
        var container = CreateClient().GetBlobContainerClient(ContainerName);
        await container.GetBlobClient(storageKey).DeleteIfExistsAsync();
    }

    private static string SanitizeFileName(string fileName)
    {
        fileName = Path.GetFileName(fileName);
        return string.Concat(fileName.Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_'));
    }
}
