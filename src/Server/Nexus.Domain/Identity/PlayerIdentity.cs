using Nexus.SharedKernel;

namespace Nexus.Domain.Identity;

/// <summary>
/// Identidade persistente de uma pessoa neste servidor, sem cadastro externo.
/// O navegador guarda o segredo; o servidor guarda apenas o hash.
/// </summary>
public sealed class PlayerIdentity : AggregateRoot<IdentityId>
{
    public const int DisplayNameMaxLength = 40;

    private PlayerIdentity()
    {
    }

    public string DisplayName { get; private set; } = string.Empty;

    public string SecretHash { get; private set; } = string.Empty;

    /// <summary>Identidade do dono da instalação (o mestre).</summary>
    public bool IsHost { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastSeenAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsRevoked => RevokedAt is not null;

    public static PlayerIdentity Create(string displayName, string secretHash, DateTimeOffset now, bool isHost = false) =>
        new()
        {
            Id = IdentityId.New(),
            DisplayName = Guard.Text(displayName, "nome de exibição", DisplayNameMaxLength),
            SecretHash = secretHash,
            IsHost = isHost,
            CreatedAt = now,
            LastSeenAt = now,
        };

    public void Rename(string displayName)
    {
        DisplayName = Guard.Text(displayName, "nome de exibição", DisplayNameMaxLength);
        Touch();
    }

    public void MarkSeen(DateTimeOffset now) => LastSeenAt = now;

    public void Revoke(DateTimeOffset now)
    {
        if (IsHost)
        {
            throw new DomainRuleException("identidade_do_mestre", "A identidade do mestre não pode ser revogada.");
        }

        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = now;
        Touch();
        Raise(new IdentityRevoked(Id, now));
    }
}

public sealed record IdentityRevoked(IdentityId IdentityId, DateTimeOffset OccurredAt) : IDomainEvent;
