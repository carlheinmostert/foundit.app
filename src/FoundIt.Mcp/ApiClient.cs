using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace FoundIt.Mcp;

/// <summary>
/// HTTP client wrapper for the FoundIt API. Handles JWT auth and JSON serialization.
/// Configured via FOUNDIT_API_URL and FOUNDIT_API_TOKEN environment variables.
/// </summary>
public sealed class ApiClient : IApiClient, IDisposable
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public ApiClient()
    {
        var baseUrl = Environment.GetEnvironmentVariable("FOUNDIT_API_URL")
            ?? throw new InvalidOperationException(
                "FOUNDIT_API_URL environment variable is required. " +
                "Set it to your FoundIt API base URL (e.g. https://api.foundit.app).");

        var token = Environment.GetEnvironmentVariable("FOUNDIT_API_TOKEN")
            ?? throw new InvalidOperationException(
                "FOUNDIT_API_TOKEN environment variable is required. " +
                "Set it to a valid JWT access token for your FoundIt account.");

        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<T?> GetAsync<T>(string path, CancellationToken ct = default)
    {
        var response = await _http.GetAsync(path, ct);
        await EnsureSuccess(response);
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }

    public async Task<string> GetStringAsync(string path, CancellationToken ct = default)
    {
        var response = await _http.GetAsync(path, ct);
        await EnsureSuccess(response);
        return await response.Content.ReadAsStringAsync(ct);
    }

    public async Task<T?> PostAsync<T>(string path, object? body = null, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync(path, body, JsonOptions, ct);
        await EnsureSuccess(response);
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            return default;
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }

    public async Task PostAsync(string path, object? body = null, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync(path, body, JsonOptions, ct);
        await EnsureSuccess(response);
    }

    public async Task<T?> PatchAsync<T>(string path, object body, CancellationToken ct = default)
    {
        var content = JsonContent.Create(body, options: JsonOptions);
        var response = await _http.PatchAsync(path, content, ct);
        await EnsureSuccess(response);
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }

    public async Task DeleteAsync(string path, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync(path, ct);
        await EnsureSuccess(response);
    }

    private static async Task EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"FoundIt API returned {(int)response.StatusCode}: {body}");
        }
    }

    public void Dispose() => _http.Dispose();
}
