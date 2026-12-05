using Microsoft.AspNetCore.SignalR;
using Nexus.Application.Abstractions;
using Nexus.Application.Rooms;
using Nexus.Domain.Authorization;
using Nexus.Domain.Rooms;

namespace Nexus.Api.Realtime;

/// <summary>
/// Traduz eventos de domínio em mensagens SignalR. Jogadores recebem apenas um aviso com a nova
/// versão e buscam o estado projetado para eles; o mestre recebe a visão administrativa.
/// </summary>
internal sealed class RoomNotifications(IHubContext<TableHub> hub, ConnectionRegistry registry, RoomService rooms) :
    IDomainEventSubscriber<ParticipantJoinRequested>,
    IDomainEventSubscriber<ParticipantDecided>,
    IDomainEventSubscriber<RoomStatusChanged>,
    IDomainEventSubscriber<RoomCodeRegenerated>,
    IDomainEventSubscriber<ParticipantPermissionsChanged>
{
    public async Task HandleAsync(ParticipantJoinRequested e, CancellationToken cancellationToken)
    {
        await hub.Clients.Group(TableHub.MasterGroup(e.RoomId))
            .SendAsync(HubEvents.JoinRequested, new JoinRequestedMessage(e.RoomId.Value, e.ParticipantId.Value, e.DisplayName, e.Role.ToString()), cancellationToken);
        await PushAdminAsync(e.RoomId, cancellationToken);
    }

    public async Task HandleAsync(ParticipantDecided e, CancellationToken cancellationToken)
    {
        await hub.Clients.Group(TableHub.IdentityGroup(e.IdentityId))
            .SendAsync(HubEvents.JoinDecided, new JoinDecidedMessage(e.RoomId.Value, e.ParticipantId.Value, e.Status.ToString()), cancellationToken);

        if (e.Status != ParticipantStatus.Approved)
        {
            // Revogação: avisa e encerra as conexões de sala do participante.
            await hub.Clients.Group(TableHub.IdentityGroup(e.IdentityId))
                .SendAsync(HubEvents.AccessRevoked, new AccessRevokedMessage(e.RoomId.Value, e.Status.ToString()), cancellationToken);
            registry.Abort(e.RoomId, p => p == e.ParticipantId);
        }

        await NotifyRoomAsync(e.RoomId, "participantes", cancellationToken);
    }

    public async Task HandleAsync(RoomStatusChanged e, CancellationToken cancellationToken)
    {
        if (e.Status == RoomStatus.Closed)
        {
            var admin = await rooms.GetAdminAsync(e.RoomId, cancellationToken);
            var masters = admin.Participants.Where(p => p.EffectivePermissions.Contains(PermissionCatalog.RoomManage)).Select(p => p.Id).ToHashSet();
            await hub.Clients.Group(TableHub.RoomGroup(e.RoomId))
                .SendAsync(HubEvents.AccessRevoked, new AccessRevokedMessage(e.RoomId.Value, "sala_encerrada"), cancellationToken);
            registry.Abort(e.RoomId, p => !masters.Contains(p.Value));
        }

        await NotifyRoomAsync(e.RoomId, $"status:{e.Status}", cancellationToken);
    }

    public Task HandleAsync(RoomCodeRegenerated e, CancellationToken cancellationToken) =>
        PushAdminAsync(e.RoomId, cancellationToken);

    public Task HandleAsync(ParticipantPermissionsChanged e, CancellationToken cancellationToken) =>
        NotifyRoomAsync(e.RoomId, "permissoes", cancellationToken);

    private async Task NotifyRoomAsync(Domain.RoomId roomId, string reason, CancellationToken cancellationToken)
    {
        var admin = await rooms.GetAdminAsync(roomId, cancellationToken);
        await hub.Clients.Group(TableHub.RoomGroup(roomId))
            .SendAsync(HubEvents.RoomChanged, new RoomChangedMessage(roomId.Value, admin.Version, reason), cancellationToken);
        await hub.Clients.Group(TableHub.MasterGroup(roomId)).SendAsync(HubEvents.AdminRoomUpdated, admin, cancellationToken);
    }

    private async Task PushAdminAsync(Domain.RoomId roomId, CancellationToken cancellationToken)
    {
        var admin = await rooms.GetAdminAsync(roomId, cancellationToken);
        await hub.Clients.Group(TableHub.MasterGroup(roomId)).SendAsync(HubEvents.AdminRoomUpdated, admin, cancellationToken);
    }
}
