using Nexus.Application.Abstractions;
using Nexus.Domain;
using Nexus.Domain.Auditing;
using Nexus.SharedKernel;

namespace Nexus.Application.Administration;

public sealed record AuditView(long Id, DateTimeOffset OccurredAt, Guid ActorId, string Action, string TargetType, string TargetId, string? Details, Guid? CampaignId);

public sealed record KnownIdentity(Guid IdentityId, string DisplayName, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt, bool Revoked, IReadOnlyList<string> Rooms);

/// <summary>Consultas e ações administrativas globais do mestre.</summary>
public sealed class AdministrationService(
    IAuditLog audit,
    IIdentityRepository identities,
    IRoomRepository rooms,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<IReadOnlyList<AuditView>> ListAuditAsync(Guid? campaignId, int take, CancellationToken cancellationToken = default) =>
        [.. (await audit.ListAsync(campaignId is { } id ? new CampaignId(id) : null, take, cancellationToken))
            .Select(a => new AuditView(a.Id, a.OccurredAt, a.ActorId.Value, a.Action, a.TargetType, a.TargetId, a.Details, a.CampaignId?.Value))];

    public async Task<IReadOnlyList<KnownIdentity>> ListIdentitiesAsync(CancellationToken cancellationToken = default)
    {
        var result = new List<KnownIdentity>();
        foreach (var identity in await identities.ListPlayersAsync(cancellationToken))
        {
            var memberships = await rooms.ListByIdentityAsync(identity.Id, cancellationToken);
            result.Add(new KnownIdentity(
                identity.Id.Value,
                identity.DisplayName,
                identity.CreatedAt,
                identity.LastSeenAt,
                identity.IsRevoked,
                [.. memberships.Select(r => r.Name)]));
        }

        return result;
    }

    /// <summary>
    /// Revoga a identidade em todas as salas desta instalação. O jogador perde as sessões abertas
    /// e precisará criar uma nova identidade, que passará novamente pela aprovação do mestre.
    /// </summary>
    public async Task RevokeIdentityAsync(Actor actor, Guid identityId, CancellationToken cancellationToken = default)
    {
        var identity = await identities.FindAsync(new IdentityId(identityId), cancellationToken)
            ?? throw new NotFoundException("Identidade", identityId);
        var now = clock.GetUtcNow();
        identity.Revoke(now);
        audit.Record(AuditEntry.Record(actor.Id, "identidade.revogar", "identidade", identity.Id.ToString(), now, details: identity.DisplayName));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
