using System.Net;
using System.Net.Http.Json;
using static Nexus.IntegrationTests.Api.RoomTestKit;

namespace Nexus.IntegrationTests.Api;

public sealed class AdministrationTests
{
    [Fact]
    public async Task AuditLog_RecordsAdministrativeActionsPerCampaign()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory);
        var (player, _) = await factory.CreatePlayerClientAsync("Lia");
        var join = await JoinAsync(player, room.AccessCode);
        await CommandAsync(host, $"/api/salas/{room.Id}/participantes/{join.ParticipantId}/aprovar");
        await CommandAsync(host, $"/api/salas/{room.Id}/participantes/{join.ParticipantId}/expulsar");

        var entries = await host.GetFromJsonAsync<List<AuditDto>>("/api/administracao/auditoria");

        Assert.Equal(["participante.expulsar", "participante.aprovar", "sala.criar", "campanha.criar"], entries!.Select(e => e.Action));
        using var forbidden = await player.GetAsync("/api/administracao/auditoria");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        player.Dispose();
        host.Dispose();
    }

    [Fact]
    public async Task RevokedIdentity_LosesAllAccessImmediately()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory, new { name = "Mesa", maxPlayers = 4, requireApproval = false });
        var (player, credentials) = await factory.CreatePlayerClientAsync("Rex");
        await JoinAsync(player, room.AccessCode);
        var session = await OpenSessionAsync(player, room.Id);
        var hub = await HubProbe.ConnectAsync(factory, session.AccessToken);

        var known = await host.GetFromJsonAsync<List<IdentityDto>>("/api/administracao/identidades");
        Assert.Contains(known!, i => i.IdentityId == credentials.IdentityId && i.Rooms.Contains("Mesa"));

        using (var revoke = await host.PostAsync($"/api/administracao/identidades/{credentials.IdentityId}/revogar", null))
        {
            Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        }

        await hub.Closed.WaitAsync(TimeSpan.FromSeconds(5));
        await hub.DisposeAsync();

        using var stateAttempt = await player.GetAsync($"/api/salas/{room.Id}/estado");
        Assert.Equal(HttpStatusCode.Unauthorized, stateAttempt.StatusCode);

        using var anonymous = factory.CreateRemoteClient();
        using var login = await anonymous.PostAsJsonAsync("/api/identidades/token", new { credentials.IdentityId, credentials.Secret });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        player.Dispose();
        host.Dispose();
    }

    private sealed record AuditDto(string Action, string TargetType);

    private sealed record IdentityDto(Guid IdentityId, string DisplayName, bool Revoked, List<string> Rooms);
}
