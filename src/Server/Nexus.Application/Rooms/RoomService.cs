using FluentValidation;
using Nexus.Application.Abstractions;
using Nexus.Application.Identity;
using Nexus.Domain;
using Nexus.Domain.Auditing;
using Nexus.Domain.Authorization;
using Nexus.Domain.Campaigns;
using Nexus.Domain.Rooms;
using Nexus.SharedKernel;

namespace Nexus.Application.Rooms;

/// <summary>
/// Casos de uso de salas. O servidor do mestre é a fonte autoritativa: toda permissão é
/// reavaliada a partir do estado gravado, nunca a partir do que o cliente informa.
/// </summary>
public sealed class RoomService(
    IRoomRepository rooms,
    ICampaignRepository campaigns,
    IdentityService identityService,
    IAuditLog audit,
    IOperationLog operations,
    IUnitOfWork unitOfWork,
    ISecretHasher hasher,
    ITokenIssuer tokens,
    IPresenceTracker presence,
    IValidator<CreateRoomRequest> createValidator,
    IValidator<UpdateRoomRequest> updateValidator,
    IValidator<JoinRoomRequest> joinValidator,
    IValidator<SetPermissionRequest> permissionValidator,
    TimeProvider clock)
{
    // ---------- Mestre: gestão da sala ----------

    public async Task<RoomAdminView> CreateAsync(Actor actor, Guid campaignId, CreateRoomRequest request, CancellationToken cancellationToken = default)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var campaign = await campaigns.FindAsync(new CampaignId(campaignId), cancellationToken)
            ?? throw new NotFoundException("Campanha", campaignId);
        if (campaign.Status == CampaignStatus.Archived)
        {
            throw new DomainRuleException("campanha_arquivada", "Restaure a campanha antes de abrir uma sala.");
        }

        var host = await identityService.EnsureHostAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var room = Room.Create(
            campaign.Id,
            new RoomSettings(request.Name, request.MaxPlayers, request.Visibility, request.AllowSpectators, request.RequireApproval),
            host.Id,
            host.DisplayName,
            now);
        if (!string.IsNullOrEmpty(request.Password))
        {
            room.SetPasswordHash(hasher.Hash(request.Password));
        }

        rooms.Add(room);
        Audit(actor, "sala.criar", room, now, room.Name);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToAdminView(room);
    }

    public async Task<IReadOnlyList<RoomAdminView>> ListByCampaignAsync(Guid campaignId, CancellationToken cancellationToken = default) =>
        [.. (await rooms.ListByCampaignAsync(new CampaignId(campaignId), cancellationToken)).Select(ToAdminView)];

    public async Task<RoomAdminView> GetAdminAsync(Guid roomId, CancellationToken cancellationToken = default) =>
        ToAdminView(await LoadAsync(roomId, cancellationToken));

    public async Task<RoomAdminView> UpdateSettingsAsync(Actor actor, Guid roomId, UpdateRoomRequest request, CancellationToken cancellationToken = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        return await ExecuteAsync(actor, roomId, "sala.configurar", new CommandOptions(null, request.ExpectedVersion), (room, _) =>
            room.UpdateSettings(new RoomSettings(request.Name, request.MaxPlayers, request.Visibility, request.AllowSpectators, request.RequireApproval)),
            cancellationToken);
    }

    public Task<RoomAdminView> SetPasswordAsync(Actor actor, Guid roomId, SetRoomPasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Password is { Length: > 128 })
        {
            throw new DomainRuleException("senha_muito_longa", "A senha aceita no máximo 128 caracteres.");
        }

        return ExecuteAsync(actor, roomId, "sala.senha", CommandOptions.None, (room, _) =>
            room.SetPasswordHash(string.IsNullOrEmpty(request.Password) ? null : hasher.Hash(request.Password)),
            cancellationToken);
    }

    public Task<RoomAdminView> RegenerateCodeAsync(Actor actor, Guid roomId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "sala.regenerar_codigo", options, (room, now) => room.RegenerateCode(now), cancellationToken);

    public Task<RoomAdminView> PauseAsync(Actor actor, Guid roomId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "sala.pausar", options, (room, now) => room.Pause(now), cancellationToken);

    public Task<RoomAdminView> ResumeAsync(Actor actor, Guid roomId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "sala.retomar", options, (room, now) => room.Resume(now), cancellationToken);

    public Task<RoomAdminView> CloseAsync(Actor actor, Guid roomId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "sala.encerrar", options, (room, now) => room.Close(now), cancellationToken);

    public Task<RoomAdminView> ApproveAsync(Actor actor, Guid roomId, Guid participantId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "participante.aprovar", options, (room, now) => room.Approve(new ParticipantId(participantId), now), cancellationToken, participantId);

    public Task<RoomAdminView> RejectAsync(Actor actor, Guid roomId, Guid participantId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "participante.rejeitar", options, (room, now) => room.Reject(new ParticipantId(participantId), now), cancellationToken, participantId);

    public Task<RoomAdminView> KickAsync(Actor actor, Guid roomId, Guid participantId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "participante.expulsar", options, (room, now) => room.Kick(new ParticipantId(participantId), now), cancellationToken, participantId);

    public Task<RoomAdminView> BlockAsync(Actor actor, Guid roomId, Guid participantId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "participante.bloquear", options, (room, now) => room.Block(new ParticipantId(participantId), now), cancellationToken, participantId);

    public Task<RoomAdminView> UnblockAsync(Actor actor, Guid roomId, Guid participantId, CommandOptions options, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "participante.desbloquear", options, (room, now) => room.Unblock(new ParticipantId(participantId), now), cancellationToken, participantId);

    public Task<RoomAdminView> ChangeRoleAsync(Actor actor, Guid roomId, Guid participantId, ChangeRoleRequest request, CancellationToken cancellationToken = default) =>
        ExecuteAsync(actor, roomId, "participante.papel", CommandOptions.None, (room, _) => room.ChangeRole(new ParticipantId(participantId), request.Role), cancellationToken, participantId);

    public async Task<RoomAdminView> SetPermissionAsync(Actor actor, Guid roomId, Guid participantId, SetPermissionRequest request, CancellationToken cancellationToken = default)
    {
        await permissionValidator.ValidateAndThrowAsync(request, cancellationToken);
        return await ExecuteAsync(actor, roomId, "participante.permissao", CommandOptions.None, (room, now) =>
            room.SetPermission(new ParticipantId(participantId), request.Permission, request.Allowed, now), cancellationToken, participantId);
    }

    // ---------- Jogadores: entrada e sessão ----------

    public async Task<RoomLookup> LookupAsync(string code, CancellationToken cancellationToken = default)
    {
        var room = await FindByCodeAsync(code, cancellationToken);
        var campaign = await campaigns.FindAsync(room.CampaignId, cancellationToken);
        return new RoomLookup(room.Name, campaign?.Name ?? string.Empty, room.Status, room.HasPassword, room.AllowSpectators);
    }

    public async Task<IReadOnlyList<PublicRoom>> ListPublicAsync(CancellationToken cancellationToken = default)
    {
        var result = new List<PublicRoom>();
        foreach (var campaign in await campaigns.ListAsync(includeArchived: false, cancellationToken))
        {
            foreach (var room in await rooms.ListByCampaignAsync(campaign.Id, cancellationToken))
            {
                if (room.Visibility == RoomVisibility.Public && room.Status == RoomStatus.Open)
                {
                    result.Add(new PublicRoom(room.Name, campaign.Name, room.AccessCode.Display, room.HasPassword, room.ApprovedPlayers, room.MaxPlayers));
                }
            }
        }

        return result;
    }

    public async Task<JoinResult> JoinAsync(Actor actor, JoinRoomRequest request, CancellationToken cancellationToken = default)
    {
        await joinValidator.ValidateAndThrowAsync(request, cancellationToken);
        var identity = await identityService.LoadActiveAsync(actor, cancellationToken);
        var room = await FindByCodeAsync(request.Code, cancellationToken);

        var existing = room.FindByIdentity(identity.Id);
        if (identity.IsHost)
        {
            var master = existing ?? throw new ForbiddenException("O mestre desta instalação não pertence a esta sala.");
            return new JoinResult(room.Id.Value, master.Id.Value, master.Status, master.Role);
        }

        var alreadyApproved = existing is { Status: ParticipantStatus.Approved };
        if (room.HasPassword && !alreadyApproved
            && (string.IsNullOrEmpty(request.Password) || !hasher.Verify(request.Password, room.PasswordHash!)))
        {
            throw new ForbiddenException("Senha da sala incorreta.");
        }

        var displayName = string.IsNullOrWhiteSpace(request.DisplayName) ? identity.DisplayName : request.DisplayName;
        var participant = room.RequestJoin(identity.Id, displayName, request.AsSpectator, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new JoinResult(room.Id.Value, participant.Id.Value, participant.Status, participant.Role);
    }

    /// <summary>Emite o token de sala de um participante aprovado. Chamado a cada (re)conexão.</summary>
    public async Task<RoomSession> OpenSessionAsync(Actor actor, Guid roomId, CancellationToken cancellationToken = default)
    {
        var identity = await identityService.LoadActiveAsync(actor, cancellationToken);
        var room = await LoadAsync(roomId, cancellationToken);
        var participant = room.FindByIdentity(identity.Id);
        if (participant is null || !participant.HasAccess)
        {
            throw new ForbiddenException("Você não tem acesso a esta sala.");
        }

        if (room.Status == RoomStatus.Closed && !participant.Can(PermissionCatalog.RoomManage))
        {
            throw new DomainRuleException("sala_encerrada", "A sala está encerrada.");
        }

        identity.MarkSeen(clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var token = tokens.IssueRoomToken(identity, room, participant);
        return new RoomSession(room.Id.Value, participant.Id.Value, participant.Role, [.. participant.EffectivePermissions().Order()], token.Token, token.ExpiresAt);
    }

    /// <summary>
    /// Confere, no momento da conexão em tempo real, se o token de sala ainda é válido:
    /// participante aprovado e geração de acesso igual à do token (revogações invalidam tokens antigos).
    /// </summary>
    public async Task<Participant?> ValidateConnectionAsync(Actor actor, Guid roomId, Guid participantId, int accessGeneration, CancellationToken cancellationToken = default)
    {
        var room = await rooms.FindAsync(new RoomId(roomId), cancellationToken);
        var participant = room?.Participants.FirstOrDefault(p => p.Id.Value == participantId);
        if (room is null || participant is null || participant.IdentityId != actor.Id
            || !participant.HasAccess || participant.AccessGeneration != accessGeneration)
        {
            return null;
        }

        if (room.Status == RoomStatus.Closed && participant.Role != ParticipantRole.GameMaster)
        {
            return null;
        }

        return participant;
    }

    /// <summary>Estado da sala filtrado pelo que o participante pode receber.</summary>
    public async Task<RoomState> GetStateAsync(Actor actor, Guid roomId, CancellationToken cancellationToken = default)
    {
        var room = await LoadAsync(roomId, cancellationToken);
        var participant = room.FindByIdentity(actor.Id);
        if (participant is null)
        {
            throw new ForbiddenException("Você não pertence a esta sala.");
        }

        var campaign = await campaigns.FindAsync(room.CampaignId, cancellationToken);
        var permissions = participant.EffectivePermissions();
        var me = new SelfView(participant.Id.Value, participant.DisplayName, participant.Role, participant.Status, [.. permissions.Order()]);
        if (!participant.HasAccess)
        {
            // Sem acesso: apenas o próprio estado, sem nenhum dado da sala além do nome.
            return new RoomState(room.Id.Value, room.Name, string.Empty, room.Status, room.Version, me, []);
        }

        var online = presence.OnlineParticipants(room.Id);
        IReadOnlyList<MemberView> members = permissions.Contains(PermissionCatalog.ParticipantsView)
            ? [.. room.Participants
                .Where(p => p.Status == ParticipantStatus.Approved)
                .OrderBy(p => p.Role)
                .ThenBy(p => p.DisplayName, StringComparer.CurrentCulture)
                .Select(p => new MemberView(p.Id.Value, p.DisplayName, p.Role, online.Contains(p.Id)))]
            : [];

        return new RoomState(room.Id.Value, room.Name, campaign?.Name ?? string.Empty, room.Status, room.Version, me, members);
    }

    public async Task<RoomAdminView> GetAdminAsync(RoomId roomId, CancellationToken cancellationToken = default) =>
        ToAdminView(await rooms.FindAsync(roomId, cancellationToken) ?? throw new NotFoundException("Sala", roomId));

    // ---------- Infraestrutura interna ----------

    private async Task<RoomAdminView> ExecuteAsync(
        Actor actor,
        Guid roomId,
        string operation,
        CommandOptions options,
        Action<Room, DateTimeOffset> change,
        CancellationToken cancellationToken,
        Guid? participantId = null)
    {
        var room = await LoadAsync(roomId, cancellationToken);

        // Reenvio do mesmo comando (por exemplo, após uma reconexão): devolve o estado atual sem repetir o efeito.
        if (options.OperationId is { } opId
            && await operations.FindResultAsync<OperationReceipt>(opId, actor.Id, cancellationToken) is not null)
        {
            return ToAdminView(room);
        }

        room.EnsureVersion(options.ExpectedVersion);
        var now = clock.GetUtcNow();
        change(room, now);
        Audit(actor, operation, room, now, participantId is { } pid ? $"participante {pid}" : null);
        if (options.OperationId is { } id)
        {
            operations.Record(id, actor.Id, operation, new OperationReceipt(room.Version));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToAdminView(room);
    }

    private void Audit(Actor actor, string action, Room room, DateTimeOffset now, string? details) =>
        audit.Record(AuditEntry.Record(actor.Id, action, "sala", room.Id.ToString(), now, room.CampaignId, details));

    private async Task<Room> LoadAsync(Guid roomId, CancellationToken cancellationToken) =>
        await rooms.FindAsync(new RoomId(roomId), cancellationToken) ?? throw new NotFoundException("Sala", roomId);

    private async Task<Room> FindByCodeAsync(string code, CancellationToken cancellationToken)
    {
        // Código inválido e código inexistente recebem a mesma resposta para não facilitar enumeração.
        if (!RoomCode.TryParse(code, out var parsed))
        {
            throw new NotFoundException("Sala", "código");
        }

        return await rooms.FindByCodeAsync(parsed!, cancellationToken) ?? throw new NotFoundException("Sala", "código");
    }

    private RoomAdminView ToAdminView(Room room)
    {
        var online = presence.OnlineParticipants(room.Id);
        return new RoomAdminView(
            room.Id.Value,
            room.CampaignId.Value,
            room.Name,
            room.AccessCode.Display,
            room.AccessCodeGeneratedAt,
            room.HasPassword,
            room.MaxPlayers,
            room.Visibility,
            room.AllowSpectators,
            room.RequireApproval,
            room.Status,
            room.Version,
            [.. room.Participants
                .OrderBy(p => p.Status)
                .ThenBy(p => p.Role)
                .ThenBy(p => p.RequestedAt)
                .Select(p => new ParticipantAdminView(
                    p.Id.Value,
                    p.IdentityId.Value,
                    p.DisplayName,
                    p.Role,
                    p.Status,
                    p.RequestedAt,
                    p.DecidedAt,
                    online.Contains(p.Id),
                    [.. p.EffectivePermissions().Order()],
                    p.PermissionOverrides.ToDictionary(o => o.Permission, o => o.Allowed)))]);
    }

    private sealed record OperationReceipt(long Version);
}
