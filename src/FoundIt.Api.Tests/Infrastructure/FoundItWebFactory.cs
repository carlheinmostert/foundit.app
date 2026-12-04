using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using FoundIt.Api.Data;

namespace FoundIt.Api.Tests.Infrastructure;

public class FoundItWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            // Remove the real DbContext registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            // Add test DbContext pointing at the Testcontainers instance
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()));

            // Override Hangfire storage to use the same Testcontainers instance.
            // Program.cs calls RecurringJob.AddOrUpdate() before app.Run(). The
            // default appsettings.Development.json points DefaultConnection at
            // localhost:5433, which doesn't exist in CI. Hangfire.PostgreSql throws
            // NpgsqlException on the first storage write, which is caught by
            // Program.cs's outer try/catch, so app.Run() is never called and the
            // WebApplicationFactory server never starts. Registering a second
            // AddHangfire() here overrides JobStorage.Current (last registration
            // wins) so RecurringJob.AddOrUpdate() writes to Testcontainers instead.
            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UsePostgreSqlStorage(opts => opts.UseNpgsqlConnection(_postgres.GetConnectionString())));
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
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
