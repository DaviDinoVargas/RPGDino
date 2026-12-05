using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nexus.Infrastructure;
using Nexus.Infrastructure.Persistence;
using Nexus.Infrastructure.Storage;

namespace Nexus.IntegrationTests.Persistence;

/// <summary>Infraestrutura real (SQLite em arquivo) numa pasta temporária.</summary>
public sealed class PersistenceFixture : IAsyncDisposable
{
    private readonly TempDataDirectory _directory;

    private PersistenceFixture(TempDataDirectory directory, ServiceProvider services)
    {
        _directory = directory;
        Services = services;
    }

    public ServiceProvider Services { get; }

    public static async Task<PersistenceFixture> CreateAsync(Action<IServiceCollection>? configure = null)
    {
        var directory = new TempDataDirectory();
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddInfrastructure(new NexusPaths(directory.Path));
        configure?.Invoke(services);
        var provider = services.BuildServiceProvider();
        await provider.InitializeDatabaseAsync();
        return new PersistenceFixture(directory, provider);
    }

    public AsyncServiceScope Scope() => Services.CreateAsyncScope();

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        _directory.Dispose();
    }
}
