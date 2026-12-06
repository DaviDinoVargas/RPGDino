using Nexus.Domain;
using Nexus.Domain.Auditing;
using Nexus.Domain.Campaigns;
using Nexus.Domain.Identity;
using Nexus.Domain.Rooms;

namespace Nexus.Application.Abstractions;

/// <summary>Grava as alterações de uma operação numa única transação e publica os eventos de domínio.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICampaignRepository
{
    Task<Campaign?> FindAsync(CampaignId id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Campaign>> ListAsync(bool includeArchived, CancellationToken cancellationToken = default);

    void Add(Campaign campaign);
}

public interface IRoomRepository
{
    Task<Room?> FindAsync(RoomId id, CancellationToken cancellationToken = default);

    Task<Room?> FindByCodeAsync(RoomCode code, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Room>> ListByCampaignAsync(CampaignId campaignId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Room>> ListByIdentityAsync(IdentityId identityId, CancellationToken cancellationToken = default);

    void Add(Room room);
}

public interface IIdentityRepository
{
    Task<PlayerIdentity?> FindAsync(IdentityId id, CancellationToken cancellationToken = default);

    Task<PlayerIdentity?> FindHostAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlayerIdentity>> ListPlayersAsync(CancellationToken cancellationToken = default);

    void Add(PlayerIdentity identity);
}

public interface IAuditLog
{
    void Record(AuditEntry entry);

    Task<IReadOnlyList<AuditEntry>> ListAsync(CampaignId? campaignId, int take, CancellationToken cancellationToken = default);
}

/// <summary>
/// Registro de operações já processadas. Garante que o reenvio de um comando
/// durante uma reconexão devolva o resultado gravado em vez de repetir o efeito.
/// </summary>
public interface IOperationLog
{
    Task<T?> FindResultAsync<T>(Guid operationId, IdentityId actor, CancellationToken cancellationToken = default)
        where T : class;

    void Record<T>(Guid operationId, IdentityId actor, string operation, T result)
        where T : class;
}
