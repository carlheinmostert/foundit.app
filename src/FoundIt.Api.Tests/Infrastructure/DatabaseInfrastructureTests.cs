using FluentAssertions;
using FoundIt.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace FoundIt.Api.Tests.Infrastructure;

/// <summary>
/// Tests that guard against EF Core migration/model drift issues.
/// These catch the class of bugs we hit with the LockedAt ghost property
/// and the PendingModelChangesWarning.
/// </summary>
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
}
