using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using Nexus.Api.Hosting;

namespace Nexus.IntegrationTests.Api;

/// <summary>Servidor completo em memória com banco SQLite real numa pasta temporária.</summary>
public sealed class NexusApiFactory : WebApplicationFactory<Program>
{
    private readonly TempDataDirectory _directory;
    private readonly bool _ownsDirectory;

    public NexusApiFactory()
        : this(new TempDataDirectory(), ownsDirectory: true)
    {
    }

    /// <summary>Reabre um servidor sobre uma pasta de dados existente (simula reiniciar o anfitrião).</summary>
    public NexusApiFactory(TempDataDirectory directory, bool ownsDirectory = false)
    {
        _directory = directory;
        _ownsDirectory = ownsDirectory;
    }

    public string DataDirectory => _directory.Path;

    /// <summary>Pasta opcional com a interface compilada (index.html e pacotes).</summary>
    public string? WebRoot { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting(ServerOptions.DataDirectory, _directory.Path);
        if (WebRoot is not null)
        {
            builder.UseSetting(ServerOptions.WebRoot, WebRoot);
        }

        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, RemoteAddressFilter>());
    }

    /// <summary>Cliente que simula uma requisição vinda de outro computador da rede.</summary>
    public HttpClient CreateRemoteClient(string address = "192.168.0.42")
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(RemoteAddressFilter.Header, address);
        return client;
    }

    public async Task<HttpClient> CreateHostClientAsync()
    {
        var client = CreateClient();
        using var response = await client.PostAsync("/api/anfitriao/sessao", null);
        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<SessionDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.AccessToken);
        return client;
    }

    public async Task<(HttpClient Client, PlayerCredentials Credentials)> CreatePlayerClientAsync(string name, string address = "192.168.0.42")
    {
        var client = CreateRemoteClient(address);
        using var response = await client.PostAsJsonAsync("/api/identidades", new { displayName = name });
        response.EnsureSuccessStatusCode();
        var credentials = (await response.Content.ReadFromJsonAsync<PlayerCredentials>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", credentials.AccessToken);
        return (client, credentials);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _ownsDirectory)
        {
            _directory.Dispose();
        }
    }
}

public sealed record SessionDto(Guid IdentityId, string DisplayName, bool IsHost, string AccessToken, DateTimeOffset ExpiresAt);

public sealed record PlayerCredentials(Guid IdentityId, string DisplayName, string Secret, string AccessToken, DateTimeOffset ExpiresAt);

/// <summary>
/// O TestServer não define o IP remoto. Este filtro usa loopback por padrão e permite
/// simular outro computador pelo cabeçalho de teste.
/// </summary>
internal sealed class RemoteAddressFilter : IStartupFilter
{
    public const string Header = "X-Test-Remote-Ip";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            context.Connection.RemoteIpAddress = context.Request.Headers.TryGetValue(Header, out var value)
                ? IPAddress.Parse(value.ToString())
                : IPAddress.Loopback;
            await nextMiddleware();
        });
        next(app);
    };
}
