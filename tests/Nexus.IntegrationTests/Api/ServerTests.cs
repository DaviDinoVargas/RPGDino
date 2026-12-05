using System.Net;
using System.Net.Http.Json;

namespace Nexus.IntegrationTests.Api;

public sealed class ServerTests
{
    [Fact]
    public async Task Health_ReportsVersionAndBranding()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateClient();

        var health = await client.GetFromJsonAsync<Health>("/api/health");

        Assert.Equal("ok", health?.Status);
        Assert.False(string.IsNullOrWhiteSpace(health?.Version));
        Assert.Equal("Nexus Tabletop", health?.ProductName);
        Assert.Equal("pt-BR", health?.Language);
    }

    [Fact]
    public async Task Responses_CarrySecurityHeaders()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/health");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Startup_CreatesLocalDatabaseAndFolders()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateClient();
        using var _ = await client.GetAsync("/api/health");

        Assert.True(File.Exists(Path.Combine(factory.DataDirectory, "nexus.db")));
        Assert.True(Directory.Exists(Path.Combine(factory.DataDirectory, "Backups")));
    }

    [Fact]
    public async Task UnknownApiRoute_Returns404()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed record Health(string Status, string Version, string ProductName, string Language);
}
