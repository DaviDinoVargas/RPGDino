using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Nexus.IntegrationTests.Api;

public sealed class IdentityTests
{
    [Fact]
    public async Task Register_ReturnsSecretOnceAndUsableToken()
    {
        await using var factory = new NexusApiFactory();
        var (client, credentials) = await factory.CreatePlayerClientAsync("Lia");

        Assert.False(string.IsNullOrWhiteSpace(credentials.Secret));
        var profile = await client.GetFromJsonAsync<Profile>("/api/identidades/eu");
        Assert.Equal("Lia", profile?.DisplayName);
        Assert.False(profile?.IsHost);
        client.Dispose();
    }

    [Fact]
    public async Task Authenticate_WithSecret_RestoresIdentityAfterRestart()
    {
        await using var factory = new NexusApiFactory();
        var (client, credentials) = await factory.CreatePlayerClientAsync("Ivo");
        client.Dispose();

        using var anonymous = factory.CreateRemoteClient();
        using var ok = await anonymous.PostAsJsonAsync("/api/identidades/token", new { credentials.IdentityId, credentials.Secret });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var session = await ok.Content.ReadFromJsonAsync<SessionDto>();
        Assert.Equal(credentials.IdentityId, session?.IdentityId);

        using var wrong = await anonymous.PostAsJsonAsync("/api/identidades/token", new { credentials.IdentityId, Secret = "errado" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
    }

    [Fact]
    public async Task HostSession_IsOnlyAvailableOnHostMachine()
    {
        await using var factory = new NexusApiFactory();

        using var local = factory.CreateClient();
        using var hostResponse = await local.PostAsync("/api/anfitriao/sessao", null);
        Assert.Equal(HttpStatusCode.OK, hostResponse.StatusCode);
        Assert.True((await hostResponse.Content.ReadFromJsonAsync<SessionDto>())?.IsHost);

        using var remote = factory.CreateRemoteClient();
        using var remoteResponse = await remote.PostAsync("/api/anfitriao/sessao", null);
        Assert.Equal(HttpStatusCode.Forbidden, remoteResponse.StatusCode);
    }

    [Fact]
    public async Task HostSession_RejectsTunnelledRequests()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/anfitriao/sessao");
        request.Headers.Add("X-Forwarded-For", "203.0.113.9");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task HostIdentity_IsStableAcrossSessions()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateClient();

        using var first = await client.PostAsync("/api/anfitriao/sessao", null);
        using var second = await client.PostAsync("/api/anfitriao/sessao", null);

        var a = await first.Content.ReadFromJsonAsync<SessionDto>();
        var b = await second.Content.ReadFromJsonAsync<SessionDto>();
        Assert.Equal(a?.IdentityId, b?.IdentityId);
    }

    [Fact]
    public async Task HostCannotAuthenticateWithPlayerEndpoint()
    {
        await using var factory = new NexusApiFactory();
        using var host = await factory.CreateHostClientAsync();
        var profile = await host.GetFromJsonAsync<Profile>("/api/identidades/eu");

        using var remote = factory.CreateRemoteClient();
        using var response = await remote.PostAsJsonAsync("/api/identidades/token", new { IdentityId = profile!.IdentityId, Secret = "qualquer" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_RejectsMissingOrForgedToken()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateRemoteClient();

        using var missing = await client.GetAsync("/api/identidades/eu");
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ4In0.assinatura");
        using var forged = await client.GetAsync("/api/identidades/eu");
        Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);
    }

    [Fact]
    public async Task Register_ValidatesDisplayName()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateRemoteClient();

        using var response = await client.PostAsJsonAsync("/api/identidades", new { displayName = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_IsRateLimitedPerAddress()
    {
        await using var factory = new NexusApiFactory();
        using var client = factory.CreateRemoteClient("10.0.0.7");

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 22; i++)
        {
            using var response = await client.PostAsJsonAsync("/api/identidades/token", new { IdentityId = Guid.NewGuid(), Secret = "x" });
            statuses.Add(response.StatusCode);
        }

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
    }

    private sealed record Profile(Guid IdentityId, string DisplayName, bool IsHost);
}
