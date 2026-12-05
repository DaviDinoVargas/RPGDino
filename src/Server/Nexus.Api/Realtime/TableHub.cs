using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Nexus.Api.Security;
using Nexus.Application.Rooms;
using Nexus.Domain;
using Nexus.Domain.Authorization;

namespace Nexus.Api.Realtime;

/// <summary>
/// Canal em tempo real da mesa. A conexão com token de identidade recebe apenas as decisões
/// sobre os próprios pedidos; a conexão com token de sala entra nos grupos da sala depois que
/// o servidor confirma o acesso atual do participante.
/// </summary>
[Authorize]
public sealed class TableHub(RoomService rooms, ConnectionRegistry registry, TimeProvider clock) : Hub
{
    public const string Path = "/hubs/mesa";

    public static string IdentityGroup(IdentityId id) => $"identidade:{id}";

    public static string RoomGroup(RoomId id) => $"sala:{id}";

    public static string MasterGroup(RoomId id) => $"sala:{id}:mestre";

    public override async Task OnConnectedAsync()
    {
        var user = Context.User!;
        var actor = user.ToActor();
        await Groups.AddToGroupAsync(Context.ConnectionId, IdentityGroup(actor.Id));
        registry.Track(Context.ConnectionId, actor.Id, Context);

        if (user.RoomScope() is not { } roomId)
        {
            return;
        }

        var participantClaim = user.FindFirst(NexusClaims.Participant)?.Value;
        var generationClaim = user.FindFirst(NexusClaims.AccessGeneration)?.Value;
        if (!Guid.TryParse(participantClaim, out var participantId)
            || !int.TryParse(generationClaim, CultureInfo.InvariantCulture, out var generation))
        {
            Context.Abort();
            return;
        }

        var participant = await rooms.ValidateConnectionAsync(actor, roomId.Value, participantId, generation, Context.ConnectionAborted);
        if (participant is null)
        {
            await Clients.Caller.SendAsync(HubEvents.AccessRevoked, new AccessRevokedMessage(roomId.Value, "sem_acesso"));
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroup(roomId));
        if (participant.Can(PermissionCatalog.RoomManage))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, MasterGroup(roomId));
        }

        if (registry.Register(Context.ConnectionId, roomId, participant.Id, Context))
        {
            await Clients.Group(RoomGroup(roomId)).SendAsync(HubEvents.PresenceChanged, new PresenceMessage(roomId.Value, participant.Id.Value, true));
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (registry.Unregister(Context.ConnectionId) is { WentOffline: true } left)
        {
            await Clients.Group(RoomGroup(left.RoomId)).SendAsync(HubEvents.PresenceChanged, new PresenceMessage(left.RoomId.Value, left.ParticipantId.Value, false));
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Medição de latência para o indicador de conexão.</summary>
    public DateTimeOffset Ping() => clock.GetUtcNow();

    /// <summary>Estado autorizado da sala, usado após reconectar para descartar a projeção antiga.</summary>
    public Task<RoomState> GetState()
    {
        var roomId = Context.User!.RoomScope() ?? throw new HubException("Conexão sem sala.");
        return rooms.GetStateAsync(Context.User!.ToActor(), roomId.Value, Context.ConnectionAborted);
    }
}

/// <summary>Nomes dos eventos enviados aos clientes (documentados em docs/api/eventos-signalr.md).</summary>
public static class HubEvents
{
    public const string PresenceChanged = "presencaAlterada";
    public const string RoomChanged = "salaAlterada";
    public const string JoinRequested = "pedidoDeEntrada";
    public const string JoinDecided = "decisaoDeEntrada";
    public const string AccessRevoked = "acessoRevogado";
    public const string AdminRoomUpdated = "salaAdministrativaAtualizada";
}

public sealed record PresenceMessage(Guid RoomId, Guid ParticipantId, bool Online);

public sealed record RoomChangedMessage(Guid RoomId, long Version, string Reason);

public sealed record JoinRequestedMessage(Guid RoomId, Guid ParticipantId, string DisplayName, string Role);

public sealed record JoinDecidedMessage(Guid RoomId, Guid ParticipantId, string Status);

public sealed record AccessRevokedMessage(Guid RoomId, string Reason);
