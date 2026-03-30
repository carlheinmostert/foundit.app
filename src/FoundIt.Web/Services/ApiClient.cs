using System.Net.Http.Json;

namespace FoundIt.Web.Services;

public class ApiClient(HttpClient http, IAuthService auth) : IApiClient
{
    private void SetAuth()
    {
        var token = auth.GetToken();
        if (token is not null)
            http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<T?> GetAsync<T>(string url)
    {
        SetAuth();
        var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>();
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest body)
    {
        SetAuth();
        var response = await http.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TResponse>();
    }

    public async Task<bool> PostAsync(string url)
    {
        SetAuth();
        var response = await http.PostAsync(url, null);
        return response.IsSuccessStatusCode;
    }

    public async Task<TResponse?> PatchAsync<TRequest, TResponse>(string url, TRequest body)
    {
        SetAuth();
        var response = await http.PatchAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TResponse>();
    }

    public async Task<bool> DeleteAsync(string url)
    {
        SetAuth();
        var response = await http.DeleteAsync(url);
        return response.IsSuccessStatusCode;
    }

    public async Task<byte[]?> GetBytesAsync(string url)
    {
        SetAuth();
        var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync();
    }
}
