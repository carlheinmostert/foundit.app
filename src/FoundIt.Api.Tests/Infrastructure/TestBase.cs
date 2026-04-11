namespace FoundIt.Api.Tests.Infrastructure;

/// <summary>
/// Base class for integration tests. Provides shared access to the
/// <see cref="FoundItWebFactory"/> and an unauthenticated <see cref="HttpClient"/>.
/// Concrete test classes must be decorated with <c>[Collection("Database")]</c>
/// so they share a single <see cref="FoundItWebFactory"/> instance (and one
/// Testcontainers Postgres) across the whole run.
/// </summary>
public abstract class TestBase
{
    protected readonly FoundItWebFactory Factory;
    protected readonly HttpClient Client;

    protected TestBase(FoundItWebFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }
}
