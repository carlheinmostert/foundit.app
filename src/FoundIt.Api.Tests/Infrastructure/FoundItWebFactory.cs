using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using FoundIt.Api.Data;
using FoundIt.Api.Services;

namespace FoundIt.Api.Tests.Infrastructure;

/// <summary>
/// No-op file storage that avoids disk I/O in tests.
/// Tag creation calls GenerateAndSaveQrCodeAsync which writes files; replacing
/// the real LocalFileStorageService eliminates the filesystem dependency and
/// prevents test failures caused by content-root detection differences in CI.
/// </summary>
file sealed class NoOpFileStorageService : IFileStorageService
{
    public Task<string> SaveAsync(Stream stream, string fileName, string contentType, CancellationToken ct = default)
        => Task.FromResult($"test/{Guid.NewGuid():N}_{fileName.Replace('/', '_')}");

    public Task DeleteAsync(string path, CancellationToken ct = default)
        => Task.CompletedTask;

    public string GetUrl(string path) => $"/uploads/{path}";
}

public class FoundItWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // Override DefaultConnection so both EF Core and Hangfire use the
        // Testcontainers instance instead of the localhost:5433 dev default.
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString()
            });
        });

        builder.ConfigureServices(services =>
        {
            // Remove the real DbContext registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            // Add test DbContext pointing at the Testcontainers instance
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()));

            // Replace real file storage with a no-op stub so tag creation
            // (which writes QR-code PNGs) succeeds without disk I/O in CI.
            var fsDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IFileStorageService));
            if (fsDescriptor != null) services.Remove(fsDescriptor);
            services.AddSingleton<IFileStorageService, NoOpFileStorageService>();
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        // Testcontainers' docker stop can hang ~90s on CI and throw AggregateException.
        // Swallow to prevent a fixture-cleanup failure from failing the run after
        // all tests have already passed.
        try { await _postgres.DisposeAsync(); } catch { /* intentional */ }
        await base.DisposeAsync();
    }

    /// <summary>
    /// Registers a new account and returns an HttpClient with the Bearer token pre-configured.
    /// </summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(
        string email = "test@test.com",
        string password = "Test1234!",
        string displayName = "Test User")
    {
        var client = CreateClient();

        var registerResponse = await client.PostAsJsonAsync("/v1/auth/register", new
        {
            email,
            password,
            displayName,
            acceptTerms = true,
            acceptPrivacy = true
        });

        registerResponse.EnsureSuccessStatusCode();

        var json = await registerResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = json.GetProperty("accessToken").GetString()!;

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }
}
