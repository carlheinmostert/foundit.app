namespace FoundIt.Mcp;

public interface IApiClient
{
    Task<T?> GetAsync<T>(string path, CancellationToken ct = default);
    Task<string> GetStringAsync(string path, CancellationToken ct = default);
    Task<T?> PostAsync<T>(string path, object? body = null, CancellationToken ct = default);
    Task PostAsync(string path, object? body = null, CancellationToken ct = default);
    Task<T?> PatchAsync<T>(string path, object body, CancellationToken ct = default);
    Task DeleteAsync(string path, CancellationToken ct = default);
}
