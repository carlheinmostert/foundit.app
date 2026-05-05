using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

        // Override DefaultConnection before services are registered so that
        // AddFoundItServices picks up the test container for Hangfire too.
        // Without this, Hangfire tries to connect to localhost:5433 which
        // doesn't exist in CI, causing BackgroundJobServer.StartAsync to fail.
        builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString()
            }));

        builder.ConfigureServices(services =>
        {
            // Replace the real DbContext registration (belt-and-suspenders over
            // the config override above — ensures EF Core uses the test container).
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()));

            // Remove Hangfire's background job server: tests don't need job processing,
            // and the server would otherwise try to connect to localhost:5433 which
            // doesn't exist in CI. The IHostedService for Hangfire is identified by
            // its assembly name so this stays resilient across Hangfire version bumps.
            var hangfireHostedServices = services
                .Where(d => d.ServiceType == typeof(IHostedService) &&
                            d.ImplementationType?.Assembly.GetName().Name?.StartsWith("Hangfire") == true)
                .ToList();
            foreach (var s in hangfireHostedServices)
                services.Remove(s);
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        try
        {
            await _postgres.DisposeAsync();
        }
        catch (Exception)
        {
            // Docker's `docker stop` can hang and emit AggregateException on dispose.
            // All tests have already run at this point — teardown failure is non-fatal.
        }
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
