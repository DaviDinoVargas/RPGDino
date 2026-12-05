using Nexus.Domain.Authorization;
using Nexus.SharedKernel;

namespace Nexus.Domain.Rooms;

public enum ParticipantStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Kicked = 3,
    Blocked = 4,
}

/// <summary>Vínculo entre uma identidade e uma sala. Pertence ao agregado <see cref="Room"/>.</summary>
public sealed class Participant : Entity<ParticipantId>
{
    private readonly List<PermissionOverride> _permissionOverrides = [];

    private Participant()
    {
    }

    public RoomId RoomId { get; private set; }

    public IdentityId IdentityId { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public ParticipantRole Role { get; private set; }

    public ParticipantStatus Status { get; private set; }

    public DateTimeOffset RequestedAt { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Incrementado a cada revogação; invalida tokens de sala emitidos antes.</summary>
    public int AccessGeneration { get; private set; }

    public IReadOnlyCollection<PermissionOverride> PermissionOverrides => _permissionOverrides.AsReadOnly();

    public bool HasAccess => Status == ParticipantStatus.Approved;

    internal static Participant Request(RoomId roomId, IdentityId identityId, string displayName, ParticipantRole role, DateTimeOffset now) =>
        new()
        {
            Id = ParticipantId.New(),
            RoomId = roomId,
            IdentityId = identityId,
            DisplayName = Guard.Text(displayName, "nome de exibição", 40),
            Role = role,
            Status = ParticipantStatus.Pending,
            RequestedAt = now,
        };

    internal void Rerequest(string displayName, ParticipantRole role, DateTimeOffset now)
    {
        DisplayName = Guard.Text(displayName, "nome de exibição", 40);
        Role = role;
        Status = ParticipantStatus.Pending;
        RequestedAt = now;
        DecidedAt = null;
    }

    internal void Rename(string displayName) => DisplayName = Guard.Text(displayName, "nome de exibição", 40);

    internal void Decide(ParticipantStatus status, DateTimeOffset now)
    {
        var revokes = Status == ParticipantStatus.Approved && status != ParticipantStatus.Approved;
        Status = status;
        DecidedAt = now;
        if (revokes)
        {
            AccessGeneration++;
        }
    }

    internal void ChangeRole(ParticipantRole role)
    {
        if (role == ParticipantRole.GameMaster)
        {
            throw new DomainRuleException("papel_invalido", "O papel de mestre é exclusivo do anfitrião.");
        }

        Role = role;
    }

    internal void SetPermission(string permission, bool? allowed)
    {
        if (!PermissionCatalog.Assignable.Contains(permission))
        {
            throw new DomainRuleException("permissao_desconhecida", $"Permissão '{permission}' não pode ser atribuída.");
        }

        _permissionOverrides.RemoveAll(o => o.Permission == permission);
        if (allowed is { } value)
        {
            _permissionOverrides.Add(new PermissionOverride(permission, value));
        }
    }

    /// <summary>
    /// Permissões efetivas: padrão do papel, com exceções individuais.
    /// Uma negação individual sempre vence a concessão do papel.
    /// </summary>
    public IReadOnlySet<string> EffectivePermissions()
    {
        if (!HasAccess)
        {
            return new HashSet<string>();
        }

        var result = new HashSet<string>(RolePermissions.For(Role), StringComparer.Ordinal);
        if (Role == ParticipantRole.GameMaster)
        {
            return result;
        }

        foreach (var o in _permissionOverrides)
        {
            if (o.Allowed)
            {
                result.Add(o.Permission);
            }
            else
            {
                result.Remove(o.Permission);
            }
        }

        return result;
    }

    public bool Can(string permission) => EffectivePermissions().Contains(permission);
}

/// <summary>Exceção individual a uma permissão do papel.</summary>
public sealed record PermissionOverride(string Permission, bool Allowed);
