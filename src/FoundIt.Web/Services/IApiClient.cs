namespace FoundIt.Web.Services;

public interface IApiClient
{
    Task<T?> GetAsync<T>(string url);
    Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest body);
    Task<TResponse?> PatchAsync<TRequest, TResponse>(string url, TRequest body);
    Task<bool> DeleteAsync(string url);
    Task<bool> PostAsync(string url);
    Task<byte[]?> GetBytesAsync(string url);
}
