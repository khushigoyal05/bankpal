namespace BankPal.Services;

public class LocalFileStore(IWebHostEnvironment env, IConfiguration config) : IFileStore
{
    // Kept outside wwwroot so files are never served statically; downloads go through the authorized endpoint.
    // /home is the only persisted path on Azure App Service Linux.
    private string RootPath =>
        config["FileStore:LocalPath"]
        ?? (env.IsDevelopment()
            ? Path.Combine(env.ContentRootPath, "App_Data", "uploads")
            : "/home/uploads");

    public async Task<string> SaveAsync(string containerName, string fileName, Stream content, string contentType)
    {
        var dir = Path.Combine(RootPath, containerName);
        Directory.CreateDirectory(dir);
        var storageKey = $"{containerName}/{Guid.NewGuid():N}_{SanitizeFileName(fileName)}";
        var fullPath = Path.Combine(RootPath, storageKey.Replace('/', Path.DirectorySeparatorChar));
        await using var fs = new FileStream(fullPath, FileMode.Create);
        await content.CopyToAsync(fs);
        return storageKey;
    }

    public Task<Stream?> GetAsync(string containerName, string storageKey)
    {
        var fullPath = Path.Combine(RootPath, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath)) return Task.FromResult<Stream?>(null);
        return Task.FromResult<Stream?>(File.OpenRead(fullPath));
    }

    public Task<string> GetDownloadUrlAsync(string containerName, string storageKey, TimeSpan expiry)
    {
        // Dev only: return a relative URL to the download endpoint
        return Task.FromResult($"/api/files/download?key={Uri.EscapeDataString(storageKey)}");
    }

    public Task DeleteAsync(string containerName, string storageKey)
    {
        var fullPath = Path.Combine(RootPath, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(fullPath)) File.Delete(fullPath);
        return Task.CompletedTask;
    }

    private static string SanitizeFileName(string fileName)
    {
        fileName = Path.GetFileName(fileName);
        return string.Concat(fileName.Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_'));
    }
}
