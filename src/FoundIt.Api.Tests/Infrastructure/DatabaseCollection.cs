namespace FoundIt.Api.Tests.Infrastructure;

// Marker for xUnit's ICollectionFixture: one FoundItWebFactory (and therefore
// one Testcontainers Postgres) shared across every test class that belongs to
// the "Database" collection. Without this, each test class spins up its own
// container. On CI the Docker daemon's `docker stop` hangs ~90s per teardown
// and emits AggregateException on dispose, which fails the run even when all
// tests pass. Sharing the container keeps disposal to a single event.
[CollectionDefinition("Database")]
public sealed class DatabaseCollection : ICollectionFixture<FoundItWebFactory>
{
}
