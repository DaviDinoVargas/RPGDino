using Nexus.Domain.Authorization;
using Nexus.SharedKernel;

namespace Nexus.Domain.Rooms;

public enum RoomStatus
{
    Open = 0,
    Paused = 1,
    Closed = 2,
}

public enum RoomVisibility
{
    Private = 0,
    Public = 1,
}

/// <summary>Configurações que o mestre controla numa sala.</summary>
public sealed record RoomSettings(
    string Name,
    int MaxPlayers,
    RoomVisibility Visibility,
    bool AllowSpectators,
    bool RequireApproval);

/// <summary>
/// Sala vinculada a uma campanha. O código, as autorizações e as revogações
/// persistem no computador do mestre e sobrevivem ao fechamento do servidor.
/// </summary>
public sealed class Room : AggregateRoot<RoomId>
{
    public const int NameMaxLength = 80;
    public const int MaxPlayersLimit = 32;

    private readonly List<Participant> _participants = [];

    private Room()
    {
    }

    public CampaignId CampaignId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public RoomCode AccessCode { get; private set; } = null!;

    public DateTimeOffset AccessCodeGeneratedAt { get; private set; }

    /// <summary>Hash da senha opcional. Nulo quando a sala não exige senha.</summary>
    public string? PasswordHash { get; private set; }

    public int MaxPlayers { get; private set; }

    public RoomVisibility Visibility { get; private set; }

    public bool AllowSpectators { get; private set; }

    public bool RequireApproval { get; private set; }

    public RoomStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<Participant> Participants => _participants.AsReadOnly();

    public bool HasPassword => PasswordHash is not null;

    public int ApprovedPlayers =>
        _participants.Count(p => p.Role == ParticipantRole.Player && p.Status == ParticipantStatus.Approved);

    public static Room Create(CampaignId campaignId, RoomSettings settings, IdentityId hostIdentity, string hostName, DateTimeOffset now)
    {
        var room = new Room
        {
            Id = RoomId.New(),
            CampaignId = campaignId,
            AccessCode = RoomCode.Generate(),
            AccessCodeGeneratedAt = now,
            Status = RoomStatus.Open,
            CreatedAt = now,
        };
        room.ApplySettings(settings);

        var master = Participant.Request(room.Id, hostIdentity, hostName, ParticipantRole.GameMaster, now);
        master.Decide(ParticipantStatus.Approved, now);
        room._participants.Add(master);

        room.Raise(new RoomCreated(room.Id, campaignId, now));
        return room;
    }

    public void UpdateSettings(RoomSettings settings)
    {
        EnsureNotClosed();
        ApplySettings(settings);
        Touch();
    }

    public void SetPasswordHash(string? passwordHash)
    {
        PasswordHash = passwordHash;
        Touch();
    }

    /// <summary>Gera um novo código. O anterior deixa de aceitar novos ingressos.</summary>
    public RoomCode RegenerateCode(DateTimeOffset now)
    {
        var previous = AccessCode;
        AccessCode = RoomCode.Generate();
        AccessCodeGeneratedAt = now;
        Touch();
        Raise(new RoomCodeRegenerated(Id, previous.Value, now));
        return AccessCode;
    }

    /// <summary>
    /// Registra o pedido de entrada. Uma identidade já aprovada é reconectada sem nova aprovação.
    /// A verificação de senha acontece antes, na aplicação, porque depende do hasher.
    /// </summary>
    public Participant RequestJoin(IdentityId identityId, string displayName, bool asSpectator, DateTimeOffset now)
    {
        var existing = _participants.FirstOrDefault(p => p.IdentityId == identityId);
        if (existing is { Status: ParticipantStatus.Blocked })
        {
            throw new DomainRuleException("participante_bloqueado", "Você foi bloqueado nesta sala.");
        }

        if (existing is { Status: ParticipantStatus.Approved })
        {
            existing.Rename(displayName);
            Touch();
            return existing;
        }

        if (Status == RoomStatus.Closed)
        {
            throw new DomainRuleException("sala_encerrada", "A sala está encerrada.");
        }

        if (Status == RoomStatus.Paused)
        {
            throw new DomainRuleException("sala_pausada", "A sala está pausada e não aceita novos participantes.");
        }

        if (asSpectator && !AllowSpectators)
        {
            throw new DomainRuleException("espectadores_desativados", "Esta sala não aceita espectadores.");
        }

        var role = asSpectator ? ParticipantRole.Spectator : ParticipantRole.Player;
        Participant participant;
        if (existing is not null)
        {
            existing.Rerequest(displayName, role, now);
            participant = existing;
        }
        else
        {
            participant = Participant.Request(Id, identityId, displayName, role, now);
            _participants.Add(participant);
        }

        Touch();
        Raise(new ParticipantJoinRequested(Id, participant.Id, participant.DisplayName, role, now));

        if (!RequireApproval)
        {
            Approve(participant.Id, now);
        }

        return participant;
    }

    public void Approve(ParticipantId participantId, DateTimeOffset now)
    {
        var participant = Find(participantId);
        if (participant.Status == ParticipantStatus.Approved)
        {
            return;
        }

        if (participant.Role == ParticipantRole.Player && ApprovedPlayers >= MaxPlayers)
        {
            throw new DomainRuleException("sala_cheia", $"A sala já possui {MaxPlayers} jogadores.");
        }

        participant.Decide(ParticipantStatus.Approved, now);
        Touch();
        Raise(new ParticipantDecided(Id, participant.Id, participant.IdentityId, ParticipantStatus.Approved, now));
    }

    public void Reject(ParticipantId participantId, DateTimeOffset now) =>
        Decide(participantId, ParticipantStatus.Rejected, now, requirePending: true);

    /// <summary>Expulsa: encerra o acesso, mas a pessoa pode pedir para entrar de novo.</summary>
    public void Kick(ParticipantId participantId, DateTimeOffset now) =>
        Decide(participantId, ParticipantStatus.Kicked, now);

    /// <summary>Bloqueia: encerra o acesso e recusa novos pedidos da mesma identidade.</summary>
    public void Block(ParticipantId participantId, DateTimeOffset now) =>
        Decide(participantId, ParticipantStatus.Blocked, now);

    public void Unblock(ParticipantId participantId, DateTimeOffset now)
    {
        var participant = Find(participantId);
        if (participant.Status != ParticipantStatus.Blocked)
        {
            return;
        }

        participant.Decide(ParticipantStatus.Kicked, now);
        Touch();
    }

    public void ChangeRole(ParticipantId participantId, ParticipantRole role)
    {
        var participant = FindNonMaster(participantId);
        if (role == ParticipantRole.Player && participant.Role != ParticipantRole.Player
            && participant.Status == ParticipantStatus.Approved && ApprovedPlayers >= MaxPlayers)
        {
            throw new DomainRuleException("sala_cheia", $"A sala já possui {MaxPlayers} jogadores.");
        }

        participant.ChangeRole(role);
        Touch();
        Raise(new ParticipantPermissionsChanged(Id, participant.Id, DateTimeOffset.UtcNow));
    }

    public void SetPermission(ParticipantId participantId, string permission, bool? allowed, DateTimeOffset now)
    {
        var participant = FindNonMaster(participantId);
        participant.SetPermission(permission, allowed);
        Touch();
        Raise(new ParticipantPermissionsChanged(Id, participant.Id, now));
    }

    public void Pause(DateTimeOffset now) => ChangeStatus(RoomStatus.Paused, now);

    public void Resume(DateTimeOffset now) => ChangeStatus(RoomStatus.Open, now);

    public void Close(DateTimeOffset now) => ChangeStatus(RoomStatus.Closed, now);

    public Participant? FindByIdentity(IdentityId identityId) =>
        _participants.FirstOrDefault(p => p.IdentityId == identityId);

    public Participant Find(ParticipantId participantId) =>
        _participants.FirstOrDefault(p => p.Id == participantId)
        ?? throw new NotFoundException("Participante", participantId);

    private Participant FindNonMaster(ParticipantId participantId)
    {
        var participant = Find(participantId);
        if (participant.Role == ParticipantRole.GameMaster)
        {
            throw new DomainRuleException("participante_mestre", "O mestre não pode ser alterado por esta operação.");
        }

        return participant;
    }

    private void Decide(ParticipantId participantId, ParticipantStatus status, DateTimeOffset now, bool requirePending = false)
    {
        var participant = FindNonMaster(participantId);
        if (requirePending && participant.Status != ParticipantStatus.Pending)
        {
            throw new DomainRuleException("pedido_inexistente", "Não há pedido pendente para este participante.");
        }

        if (participant.Status == status)
        {
            return;
        }

        participant.Decide(status, now);
        Touch();
        Raise(new ParticipantDecided(Id, participant.Id, participant.IdentityId, status, now));
    }

    private void ChangeStatus(RoomStatus status, DateTimeOffset now)
    {
        if (Status == status)
        {
            return;
        }

        Status = status;
        Touch();
        Raise(new RoomStatusChanged(Id, status, now));
    }

    private void ApplySettings(RoomSettings settings)
    {
        Name = Guard.Text(settings.Name, "nome da sala", NameMaxLength);
        MaxPlayers = Guard.Range(settings.MaxPlayers, "limite de jogadores", 1, MaxPlayersLimit);
        if (MaxPlayers < ApprovedPlayers)
        {
            throw new DomainRuleException("limite_abaixo_do_atual", $"Já existem {ApprovedPlayers} jogadores aprovados.");
        }

        Visibility = settings.Visibility;
        AllowSpectators = settings.AllowSpectators;
        RequireApproval = settings.RequireApproval;
    }

    private void EnsureNotClosed()
    {
        if (Status == RoomStatus.Closed)
        {
            throw new DomainRuleException("sala_encerrada", "A sala está encerrada.");
        }
    }
}

public sealed record RoomCreated(RoomId RoomId, CampaignId CampaignId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record RoomCodeRegenerated(RoomId RoomId, string PreviousCode, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record RoomStatusChanged(RoomId RoomId, RoomStatus Status, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ParticipantJoinRequested(
    RoomId RoomId,
    ParticipantId ParticipantId,
    string DisplayName,
    ParticipantRole Role,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ParticipantDecided(
    RoomId RoomId,
    ParticipantId ParticipantId,
    IdentityId IdentityId,
    ParticipantStatus Status,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record ParticipantPermissionsChanged(RoomId RoomId, ParticipantId ParticipantId, DateTimeOffset OccurredAt) : IDomainEvent;
