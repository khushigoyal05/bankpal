namespace BankPal.Services;

public interface IFileStore
{
    Task<string> SaveAsync(string containerName, string fileName, Stream content, string contentType);
    Task<Stream?> GetAsync(string containerName, string storageKey);
    Task<string> GetDownloadUrlAsync(string containerName, string storageKey, TimeSpan expiry);
    Task DeleteAsync(string containerName, string storageKey);
}
