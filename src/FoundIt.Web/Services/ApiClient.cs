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
        await EnsureSuccess(response);
        return await response.Content.ReadFromJsonAsync<T>();
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest body)
    {
        SetAuth();
        var response = await http.PostAsJsonAsync(url, body);
        await EnsureSuccess(response);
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
        await EnsureSuccess(response);
        return await response.Content.ReadFromJsonAsync<TResponse>();
    }

    public async Task<bool> DeleteAsync(string url)
    {
        SetAuth();
        var response = await http.DeleteAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            // Log but don't throw — callers check the bool return
            return false;
        }
        return true;
    }

    public async Task<byte[]?> GetBytesAsync(string url)
    {
        SetAuth();
        var response = await http.GetAsync(url);
        await EnsureSuccess(response);
        return await response.Content.ReadAsByteArrayAsync();
    }

    private static async Task EnsureSuccess(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;

        var body = await response.Content.ReadAsStringAsync();
        try
        {
            var problem = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(body);
            var title = problem.TryGetProperty("title", out var t) ? t.GetString() ?? "Error" : "Error";
            var detail = problem.TryGetProperty("detail", out var d) ? d.GetString() : null;
            throw new ApiException((int)response.StatusCode, title, detail);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new ApiException((int)response.StatusCode, $"HTTP {(int)response.StatusCode}", body);
        }
    }
}
