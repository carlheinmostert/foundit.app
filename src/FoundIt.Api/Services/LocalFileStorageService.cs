namespace FoundIt.Api.Services;

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;
    private readonly string _baseUrl;

    public LocalFileStorageService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredPath = configuration["FileStorage:BasePath"] ?? "uploads";
        _baseUrl = configuration["FileStorage:BaseUrl"] ?? "/uploads";

        _basePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);
    }

    public async Task<string> SaveAsync(Stream stream, string fileName, string contentType, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var sanitizedFileName = SanitizeFileName(fileName);
        var relativePath = Path.Combine(
            now.Year.ToString(),
            now.Month.ToString("D2"),
            now.Day.ToString("D2"),
            $"{Guid.NewGuid():N}_{sanitizedFileName}");

        var fullPath = Path.Combine(_basePath, relativePath);
        var directory = Path.GetDirectoryName(fullPath)!;

        Directory.CreateDirectory(directory);

        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await stream.CopyToAsync(fileStream, ct);

        return relativePath;
    }

    public Task DeleteAsync(string path, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, path);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    public string GetUrl(string path)
    {
        // Normalize path separators to forward slashes for URLs
        var urlPath = path.Replace(Path.DirectorySeparatorChar, '/');
        return $"{_baseUrl}/{urlPath}";
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
        return sanitized.Length > 100 ? sanitized[..100] : sanitized;
    }
}
