using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Nexus.Api.Hosting;

namespace Nexus.IntegrationTests.Api;

/// <summary>Servidor completo em memória com banco SQLite real numa pasta temporária.</summary>
public sealed class NexusApiFactory : WebApplicationFactory<Program>
{
    private readonly TempDataDirectory _directory = new();

    public string DataDirectory => _directory.Path;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting(ServerOptions.DataDirectory, _directory.Path);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _directory.Dispose();
        }
    }
}
