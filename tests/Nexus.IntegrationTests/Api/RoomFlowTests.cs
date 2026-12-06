using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;
using static Nexus.IntegrationTests.Api.RoomTestKit;

namespace Nexus.IntegrationTests.Api;

public sealed class RoomFlowTests
{
    [Fact]
    public async Task Player_JoinsByCode_MasterApprovesLive_AndPresenceIsBroadcast()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory);
        var masterSession = await OpenSessionAsync(host, room.Id);
        await using var masterHub = await HubProbe.ConnectAsync(factory, masterSession.AccessToken);

        var (player, credentials) = await factory.CreatePlayerClientAsync("Lia");
        var lookup = await player.GetFromJsonAsync<Dictionary<string, object>>($"/api/entrada/{room.AccessCode}");
        Assert.Equal("Mesa principal", lookup!["name"].ToString());

        await using var playerIdentityHub = await HubProbe.ConnectAsync(factory, BearerOf(player));
        var join = await JoinAsync(player, room.AccessCode.ToLowerInvariant());
        Assert.Equal("Pending", join.Status);

        await masterHub.WaitForAsync("pedidoDeEntrada", p => p.GetProperty("displayName").GetString() == "Lia");

        using (var blocked = await player.PostAsync($"/api/salas/{room.Id}/sessao", null))
        {
            Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        }

        await CommandAsync(host, $"/api/salas/{room.Id}/participantes/{join.ParticipantId}/aprovar");
        var decision = await playerIdentityHub.WaitForAsync("decisaoDeEntrada");
        Assert.Equal("Approved", decision.GetProperty("status").GetString());

        var session = await OpenSessionAsync(player, room.Id);
        Assert.Contains("chat.enviar", session.Permissions);
        await using var playerRoomHub = await HubProbe.ConnectAsync(factory, session.AccessToken);
        await masterHub.WaitForAsync("presencaAlterada", p => p.GetProperty("participantId").GetGuid() == join.ParticipantId && p.GetProperty("online").GetBoolean());

        var state = await playerRoomHub.Connection.InvokeAsync<StateDto>("GetState");
        Assert.Equal("Ecos do Abismo", state.CampaignName);
        Assert.Contains(state.Members, m => m.DisplayName == "Lia" && m.Online);
        Assert.Contains(state.Members, m => m.Role == "GameMaster");
        Assert.NotEqual(Guid.Empty, credentials.IdentityId);
        player.Dispose();
        host.Dispose();
    }

    [Fact]
    public async Task Kick_RevokesLiveConnection_AndInvalidatesOldRoomToken()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory, new { name = "Mesa", maxPlayers = 4, requireApproval = false });
        var (player, _) = await factory.CreatePlayerClientAsync("Rex");
        var join = await JoinAsync(player, room.AccessCode);
        Assert.Equal("Approved", join.Status);
        var session = await OpenSessionAsync(player, room.Id);
        var roomHub = await HubProbe.ConnectAsync(factory, session.AccessToken);

        await CommandAsync(host, $"/api/salas/{room.Id}/participantes/{join.ParticipantId}/expulsar");

        await roomHub.WaitForAsync("acessoRevogado");
        await roomHub.Closed.WaitAsync(TimeSpan.FromSeconds(5));
        await roomHub.DisposeAsync();

        // O token antigo não reabre a conexão da sala.
        var retry = await HubProbe.ConnectAsync(factory, session.AccessToken);
        await retry.WaitForAsync("acessoRevogado");
        await retry.DisposeAsync();

        using var newSession = await player.PostAsync($"/api/salas/{room.Id}/sessao", null);
        Assert.Equal(HttpStatusCode.Forbidden, newSession.StatusCode);

        // Expulso pode pedir para entrar novamente.
        Assert.Equal("Approved", (await JoinAsync(player, room.AccessCode)).Status);
        player.Dispose();
        host.Dispose();
    }

    [Fact]
    public async Task BlockedPlayer_CannotRequestAgain()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory);
        var (player, _) = await factory.CreatePlayerClientAsync("Rex");
        var join = await JoinAsync(player, room.AccessCode);

        await CommandAsync(host, $"/api/salas/{room.Id}/participantes/{join.ParticipantId}/bloquear");

        using var again = await player.PostAsJsonAsync("/api/entrada", new { code = room.AccessCode });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Contains("participante_bloqueado", await again.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        player.Dispose();
        host.Dispose();
    }

    [Fact]
    public async Task Password_IsRequiredForNewcomers()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory, new { name = "Secreta", maxPlayers = 4, password = "farol" });
        var (player, _) = await factory.CreatePlayerClientAsync("Ivo");

        using var wrong = await player.PostAsJsonAsync("/api/entrada", new { code = room.AccessCode, password = "errada" });
        Assert.Equal(HttpStatusCode.Forbidden, wrong.StatusCode);

        Assert.Equal("Pending", (await JoinAsync(player, room.AccessCode, "farol")).Status);
        player.Dispose();
        host.Dispose();
    }

    [Fact]
    public async Task RegeneratedCode_InvalidatesPreviousInvite_AndIsIdempotent()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory);
        var operation = Guid.NewGuid();

        var first = await CommandAsync(host, $"/api/salas/{room.Id}/codigo", operation);
        var replay = await CommandAsync(host, $"/api/salas/{room.Id}/codigo", operation);

        Assert.NotEqual(room.AccessCode, first.AccessCode);
        Assert.Equal(first.AccessCode, replay.AccessCode);
        Assert.Equal(first.Version, replay.Version);

        var (player, _) = await factory.CreatePlayerClientAsync("Lia");
        using var old = await player.PostAsJsonAsync("/api/entrada", new { code = room.AccessCode });
        Assert.Equal(HttpStatusCode.NotFound, old.StatusCode);
        Assert.Equal("Pending", (await JoinAsync(player, first.AccessCode)).Status);
        player.Dispose();
        host.Dispose();
    }

    [Fact]
    public async Task StaleExpectedVersion_IsRejected()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory);
        await CommandAsync(host, $"/api/salas/{room.Id}/pausar");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/salas/{room.Id}/encerrar");
        request.Headers.Add("X-Expected-Version", room.Version.ToString(System.Globalization.CultureInfo.InvariantCulture));
        using var response = await host.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        host.Dispose();
    }

    [Fact]
    public async Task State_IsProjectedPerParticipant()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory);
        var (pending, _) = await factory.CreatePlayerClientAsync("Pendente", "192.168.0.10");
        var (spectator, _) = await factory.CreatePlayerClientAsync("Espectador", "192.168.0.11");
        await JoinAsync(pending, room.AccessCode);
        var spectatorJoin = await JoinAsync(spectator, room.AccessCode, asSpectator: true);
        await CommandAsync(host, $"/api/salas/{room.Id}/participantes/{spectatorJoin.ParticipantId}/aprovar");

        var pendingState = await pending.GetFromJsonAsync<StateDto>($"/api/salas/{room.Id}/estado");
        Assert.Empty(pendingState!.Members);
        Assert.Equal(string.Empty, pendingState.CampaignName);
        Assert.Empty(pendingState.Me.Permissions);

        using (var deny = await host.PutAsJsonAsync(
            $"/api/salas/{room.Id}/participantes/{spectatorJoin.ParticipantId}/permissoes",
            new { permission = "sala.participantes.ver", allowed = false }))
        {
            deny.EnsureSuccessStatusCode();
        }

        var spectatorState = await spectator.GetFromJsonAsync<StateDto>($"/api/salas/{room.Id}/estado");
        Assert.Equal("Spectator", spectatorState!.Me.Role);
        Assert.Empty(spectatorState.Members);
        Assert.DoesNotContain("chat.enviar", spectatorState.Me.Permissions);

        using var adminAttempt = await spectator.GetAsync($"/api/salas/{room.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, adminAttempt.StatusCode);
        pending.Dispose();
        spectator.Dispose();
        host.Dispose();
    }

    [Fact]
    public async Task PausedAndClosedRooms_ControlAccess()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory, new { name = "Mesa", maxPlayers = 4, requireApproval = false });
        var (veteran, _) = await factory.CreatePlayerClientAsync("Veterano", "192.168.0.20");
        await JoinAsync(veteran, room.AccessCode);

        await CommandAsync(host, $"/api/salas/{room.Id}/pausar");
        var (newcomer, _) = await factory.CreatePlayerClientAsync("Novato", "192.168.0.21");
        using (var paused = await newcomer.PostAsJsonAsync("/api/entrada", new { code = room.AccessCode }))
        {
            Assert.Equal(HttpStatusCode.Conflict, paused.StatusCode);
        }

        await OpenSessionAsync(veteran, room.Id);

        await CommandAsync(host, $"/api/salas/{room.Id}/encerrar");
        using (var closed = await veteran.PostAsync($"/api/salas/{room.Id}/sessao", null))
        {
            Assert.Equal(HttpStatusCode.Conflict, closed.StatusCode);
        }

        await OpenSessionAsync(host, room.Id);
        veteran.Dispose();
        newcomer.Dispose();
        host.Dispose();
    }

    [Fact]
    public async Task ApprovedPlayer_ReconnectsAfterHostRestart_WithoutNewApproval()
    {
        using var directory = new TempDataDirectory();
        RoomDto room;
        PlayerCredentials credentials;
        await using (var first = new NexusApiFactory(directory))
        {
            HttpClient host;
            (host, room) = await HostWithRoomAsync(first);
            HttpClient player;
            (player, credentials) = await first.CreatePlayerClientAsync("Lia");
            var join = await JoinAsync(player, room.AccessCode);
            await CommandAsync(host, $"/api/salas/{room.Id}/participantes/{join.ParticipantId}/aprovar");
            player.Dispose();
            host.Dispose();
        }

        await using var second = new NexusApiFactory(directory);
        using var client = second.CreateRemoteClient();
        using var auth = await client.PostAsJsonAsync("/api/identidades/token", new { credentials.IdentityId, credentials.Secret });
        var session = await auth.Content.ReadFromJsonAsync<SessionDto>();
        UseToken(client, session!.AccessToken);

        var rejoin = await JoinAsync(client, room.AccessCode);
        Assert.Equal("Approved", rejoin.Status);
        var roomSession = await OpenSessionAsync(client, room.Id);
        await using var hub = await HubProbe.ConnectAsync(second, roomSession.AccessToken);
        var state = await hub.Connection.InvokeAsync<StateDto>("GetState");
        Assert.Equal(room.AccessCode, (await (await second.CreateHostClientAsync()).GetFromJsonAsync<RoomDto>($"/api/salas/{room.Id}"))!.AccessCode);
        Assert.Contains(state.Members, m => m.DisplayName == "Lia");
    }

    [Fact]
    public async Task Invite_ContainsLocalLinkWithQrCode()
    {
        await using var factory = new NexusApiFactory();
        var (host, room) = await HostWithRoomAsync(factory);

        var invite = await host.GetFromJsonAsync<InviteDto>($"/api/salas/{room.Id}/convite");

        Assert.Equal(room.AccessCode, invite!.AccessCodeDisplay);
        Assert.False(invite.ListeningOnLan);
        var local = Assert.Single(invite.Links, l => l.Kind == "local");
        Assert.EndsWith($"/entrar/{room.AccessCode.Replace("-", string.Empty, StringComparison.Ordinal)}", local.Url, StringComparison.Ordinal);
        Assert.StartsWith("<svg", local.QrSvg.TrimStart(), StringComparison.Ordinal);
        host.Dispose();
    }

    [Fact]
    public async Task PublicRooms_AreListed_PrivateRoomsAreNot()
    {
        await using var factory = new NexusApiFactory();
        var (host, _) = await HostWithRoomAsync(factory, new { name = "Privada", maxPlayers = 4 });
        var campaign = await CampaignTests.CreateAsync(host, "Aberta");
        (await host.PostAsJsonAsync($"/api/campanhas/{campaign.Id}/salas", new { name = "Pública", maxPlayers = 4, visibility = "Public" })).Dispose();

        using var anonymous = factory.CreateRemoteClient();
        var rooms = await anonymous.GetFromJsonAsync<List<Dictionary<string, object>>>("/api/entrada/salas-publicas");

        var only = Assert.Single(rooms!);
        Assert.Equal("Pública", only["name"].ToString());
        host.Dispose();
    }

    private sealed record InviteLinkDto(string Kind, string Label, string Url, string QrSvg);

    private sealed record InviteDto(string AccessCode, string AccessCodeDisplay, bool ListeningOnLan, List<InviteLinkDto> Links);
}
