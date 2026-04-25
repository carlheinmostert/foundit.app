using System.Net;
using System.Reflection;
using FluentAssertions;
using FoundIt.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace FoundIt.Api.Tests.Infrastructure;

/// <summary>
/// Tests that guard against EF Core migration/model drift issues and stale builds.
/// These catch the class of bugs we hit with the LockedAt ghost property,
/// PendingModelChangesWarning, and zombie processes serving old DLLs.
/// </summary>
[Collection("Database")]
public class DatabaseInfrastructureTests : TestBase
{
    public DatabaseInfrastructureTests(FoundItWebFactory factory) : base(factory) { }

    [Fact]
    public async Task Model_HasNoPendingMigrations()
    {
        // If this fails, the model has diverged from the migration snapshot.
        // Run: dotnet ef migrations add <Name> --project src/FoundIt.Api
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        pending.Should().BeEmpty(
            "all migrations should be applied. Pending: [{0}]",
            string.Join(", ", pending));

        // Also verify the migration assembly has a snapshot (no orphaned migrations)
        var migrationsAssembly = db.GetService<IMigrationsAssembly>();
        migrationsAssembly.ModelSnapshot.Should().NotBeNull(
            "a migration snapshot should exist");

        var defined = migrationsAssembly.Migrations.Keys.ToList();
        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
        defined.Should().BeEquivalentTo(applied,
            "every defined migration should be applied, and vice versa");
    }

    [Fact]
    public async Task AllMigrations_ApplyCleanly()
    {
        // Verifies migrations apply to a fresh database without errors.
        // This catches missing columns (like LockedAt) and ordering issues.
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var applied = await db.Database.GetAppliedMigrationsAsync();
        var pending = await db.Database.GetPendingMigrationsAsync();

        pending.Should().BeEmpty(
            "all migrations should be applied on startup. " +
            "Pending: [{0}]", string.Join(", ", pending));

        applied.Should().NotBeEmpty("at least the initial migration should exist");
    }

    [Fact]
    public async Task AllEntityTables_ExistInDatabase()
    {
        // Verifies every DbSet<T> on AppDbContext maps to an actual table.
        // Catches drift where a DbSet is added but migration is missing.
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var entityTypes = db.Model.GetEntityTypes()
            .Where(e => !e.IsOwned() && e.GetTableName() is not null)
            .Select(e => e.GetTableName()!)
            .Distinct()
            .ToList();

        foreach (var table in entityTypes)
        {
            var exists = await db.Database.ExecuteSqlRawAsync(
                $"SELECT 1 FROM information_schema.tables WHERE table_name = '{table}' LIMIT 1");

            // ExecuteSqlRaw returns -1 for SELECT; use a query instead
            var count = await db.Database
                .SqlQueryRaw<int>(
                    $"SELECT COUNT(*)::int AS \"Value\" FROM information_schema.tables WHERE table_name = '{table}'")
                .FirstAsync();

            count.Should().Be(1, $"table '{table}' should exist in the database");
        }
    }

    [Fact]
    public async Task AllMappedColumns_ExistInDatabase()
    {
        // The LockedAt bug: EF model had the column, migration never created it.
        // This test catches that by comparing EF's expected columns against the actual DB.
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var entityTypes = db.Model.GetEntityTypes()
            .Where(e => !e.IsOwned() && e.GetTableName() is not null);

        var missingColumns = new List<string>();

        foreach (var entityType in entityTypes)
        {
            var tableName = entityType.GetTableName()!;
            var expectedColumns = entityType.GetProperties()
                .Select(p => p.GetColumnName())
                .Where(c => c is not null)
                .ToList();

            foreach (var column in expectedColumns)
            {
                var count = await db.Database
                    .SqlQueryRaw<int>(
                        $"SELECT COUNT(*)::int AS \"Value\" FROM information_schema.columns " +
                        $"WHERE table_name = '{tableName}' AND column_name = '{column}'")
                    .FirstAsync();

                if (count == 0)
                {
                    missingColumns.Add($"{tableName}.{column}");
                }
            }
        }

        missingColumns.Should().BeEmpty(
            "every column in the EF model should exist in the database. " +
            "Missing: [{0}]", string.Join(", ", missingColumns));
    }

    [Fact]
    public async Task SeedData_RunsWithoutErrors()
    {
        // Verifies the seed data executed successfully by checking a known seeded table.
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var systemCategories = await db.Categories
            .Where(c => c.AccountId == null)
            .CountAsync();

        systemCategories.Should().BeGreaterThan(0,
            "system categories should be seeded on startup");

        var creditBundles = await db.CreditBundles.CountAsync();
        creditBundles.Should().BeGreaterThan(0,
            "credit bundles should be seeded on startup");
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        // Basic smoke test that the host started correctly.
        var response = await Client.GetAsync("/health");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    // --- Build / Assembly Freshness Tests ---
    // These catch zombie-process scenarios where old DLLs serve stale code.

    [Fact]
    public void LoadedAssembly_ContainsAllExpectedControllers()
    {
        // If a zombie process serves an old DLL, recently added controllers won't exist.
        // This is the canonical list — add new controllers here as they're created.
        var expectedControllers = new[]
        {
            "AuthController",
            "ItemsController",
            "TagsController",
            "CategoriesController",
            "SystemCategoriesController",
            "FamilyMembersController",
            "PhotosController",
            "NotificationsController",
            "ItemScanEventsController",
            "TagScanEventsController",
            "PrintTemplatesController",
        };

        var apiAssembly = typeof(Program).Assembly;
        var actualControllers = apiAssembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(ControllerBase)) && !t.IsAbstract)
            .Select(t => t.Name)
            .ToList();

        foreach (var expected in expectedControllers)
        {
            actualControllers.Should().Contain(expected,
                $"controller '{expected}' should be in the loaded API assembly. " +
                "If missing, a stale DLL may be loaded — kill zombie dotnet processes.");
        }
    }

    [Fact]
    public async Task AllExpectedEndpoints_AreRoutable()
    {
        // Hit every endpoint group to verify the running host serves current routes.
        // A stale DLL would 404 on recently added endpoints.
        var endpointChecks = new Dictionary<string, HttpStatusCode>
        {
            // Anonymous endpoints — should return 200
            ["/health"] = HttpStatusCode.OK,
            ["/v1/system-categories"] = HttpStatusCode.OK,
            ["/v1/print-templates"] = HttpStatusCode.OK,

            // Authenticated endpoints — 401 proves the route exists and auth is wired
            ["/v1/items"] = HttpStatusCode.Unauthorized,
            ["/v1/tags"] = HttpStatusCode.Unauthorized,
            ["/v1/categories"] = HttpStatusCode.Unauthorized,
            ["/v1/family-members"] = HttpStatusCode.Unauthorized,
            ["/v1/notifications"] = HttpStatusCode.Unauthorized,
            ["/v1/auth/me"] = HttpStatusCode.Unauthorized,
        };

        foreach (var (path, expectedStatus) in endpointChecks)
        {
            var response = await Client.GetAsync(path);

            response.StatusCode.Should().Be(expectedStatus,
                $"GET {path} should return {expectedStatus}. " +
                "If you get 404, the route doesn't exist in the running host — " +
                "check for stale DLL or missing controller registration.");
        }
    }

    [Fact]
    public void LoadedAssembly_ContainsAllExpectedEntities()
    {
        // Verifies the Shared assembly has all entity types we expect.
        // Catches a stale FoundIt.Shared.dll that's missing recently added entities.
        var expectedEntities = new[]
        {
            "Account",
            "Item",
            "ItemPhoto",
            "Tag",
            "ScanEvent",
            "Category",
            "FamilyMember",
            "Notification",
            "CreditBundle",
            "PrintProduct",
            "PrintTemplate",
            "ProductTemplate",
            "ProductCategory",
            "Order",
            "OrderItem",
            "Invoice",
        };

        var sharedAssembly = typeof(FoundIt.Shared.Models.Entities.Item).Assembly;
        var actualTypes = sharedAssembly.GetTypes()
            .Select(t => t.Name)
            .ToHashSet();

        foreach (var expected in expectedEntities)
        {
            actualTypes.Should().Contain(expected,
                $"entity '{expected}' should be in the loaded Shared assembly. " +
                "If missing, FoundIt.Shared.dll may be stale.");
        }
    }

    [Fact]
    public void LoadedAssembly_IsRecentBuild()
    {
        // Guard against running tests against a DLL that's hours/days old.
        var apiAssemblyPath = typeof(Program).Assembly.Location;
        var lastWriteUtc = File.GetLastWriteTimeUtc(apiAssemblyPath);
        var age = DateTime.UtcNow - lastWriteUtc;

        age.Should().BeLessThan(TimeSpan.FromHours(24),
            $"the API assembly at '{apiAssemblyPath}' was last built {age.TotalHours:F1}h ago. " +
            "This may indicate a stale build. Run 'dotnet build' to refresh.");
    }

    [Fact]
    public void LoadedApiAssembly_MatchesCurrentSource()
    {
        // The definitive stale-DLL check. At build time, a SHA256 hash of all .cs
        // source content is embedded in the assembly as [AssemblyMetadata("SourceHash")].
        // This test recomputes the hash from current source and compares.
        // ANY implementation change — not just new endpoints — will cause a mismatch
        // if the DLL wasn't rebuilt.
        AssertSourceHashMatches(
            typeof(Program).Assembly,
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "FoundIt.Api")),
            "FoundIt.Api");
    }

    [Fact]
    public void LoadedSharedAssembly_MatchesCurrentSource()
    {
        // Same check for FoundIt.Shared — catches stale entity/DTO changes.
        AssertSourceHashMatches(
            typeof(FoundIt.Shared.Models.Entities.Item).Assembly,
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "FoundIt.Shared")),
            "FoundIt.Shared");
    }

    private static void AssertSourceHashMatches(Assembly assembly, string projectDir, string projectName)
    {
        var embeddedHash = assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "SourceHash")
            ?.Value;

        embeddedHash.Should().NotBeNullOrEmpty(
            $"{projectName} assembly should have a SourceHash metadata attribute. " +
            "Check that the ComputeSourceHash MSBuild target is in the .csproj.");

        // Recompute using the exact same shell command as the MSBuild target.
        // This avoids locale/sort-order mismatches between C# and macOS find+sort.
        // Use ArgumentList (not Arguments string) to avoid nested-quote parsing issues.
        var psi = new System.Diagnostics.ProcessStartInfo("bash")
        {
            WorkingDirectory = projectDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add("find . -name '*.cs' ! -path './obj/*' ! -path './bin/*' -print0 | sort -z | xargs -0 cat | python3 -c 'import hashlib,sys;print(hashlib.sha256(sys.stdin.buffer.read()).hexdigest()[:16])'");
        using var proc = System.Diagnostics.Process.Start(psi)!;
        var currentHash = proc.StandardOutput.ReadToEnd().Trim();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();

        proc.ExitCode.Should().Be(0,
            $"bash hash command for {projectName} failed (exit {proc.ExitCode}). stderr: {stderr}");

        currentHash.Should().Be(embeddedHash,
            $"the {projectName} DLL was built from source with hash '{embeddedHash}' " +
            $"but current source has hash '{currentHash}'. " +
            "The running DLL is stale — rebuild with 'dotnet build' or kill zombie dotnet processes.");
    }
}
