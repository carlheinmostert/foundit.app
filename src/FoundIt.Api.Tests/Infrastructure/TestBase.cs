namespace FoundIt.Api.Tests.Infrastructure;

/// <summary>
/// Base class for integration tests. Provides shared access to the
/// <see cref="FoundItWebFactory"/> and an unauthenticated <see cref="HttpClient"/>.
/// </summary>
public abstract class TestBase : IClassFixture<FoundItWebFactory>
{
    protected readonly FoundItWebFactory Factory;
    protected readonly HttpClient Client;

    protected TestBase(FoundItWebFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }
}
