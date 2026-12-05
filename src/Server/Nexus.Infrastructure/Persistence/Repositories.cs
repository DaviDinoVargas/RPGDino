using Microsoft.EntityFrameworkCore;
using Nexus.Application.Abstractions;
using Nexus.Domain;
using Nexus.Domain.Auditing;
using Nexus.Domain.Campaigns;
using Nexus.Domain.Identity;
using Nexus.Domain.Rooms;

namespace Nexus.Infrastructure.Persistence;

internal sealed class CampaignRepository(NexusDbContext db) : ICampaignRepository
{
    public Task<Campaign?> FindAsync(CampaignId id, CancellationToken cancellationToken = default) =>
        db.Campaigns.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Campaign>> ListAsync(bool includeArchived, CancellationToken cancellationToken = default)
    {
        var query = db.Campaigns.AsQueryable();
        if (!includeArchived)
        {
            query = query.Where(c => c.Status == CampaignStatus.Active);
        }

        return await query.OrderByDescending(c => c.UpdatedAt).ToListAsync(cancellationToken);
    }

    public void Add(Campaign campaign) => db.Campaigns.Add(campaign);
}

internal sealed class RoomRepository(NexusDbContext db) : IRoomRepository
{
    public Task<Room?> FindAsync(RoomId id, CancellationToken cancellationToken = default) =>
        db.Rooms.Include(r => r.Participants).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Room?> FindByCodeAsync(RoomCode code, CancellationToken cancellationToken = default) =>
        db.Rooms.Include(r => r.Participants).FirstOrDefaultAsync(r => r.AccessCode == code, cancellationToken);

    public async Task<IReadOnlyList<Room>> ListByCampaignAsync(CampaignId campaignId, CancellationToken cancellationToken = default) =>
        await db.Rooms.Include(r => r.Participants)
            .Where(r => r.CampaignId == campaignId)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Room>> ListByIdentityAsync(IdentityId identityId, CancellationToken cancellationToken = default) =>
        await db.Rooms.Include(r => r.Participants)
            .Where(r => r.Participants.Any(p => p.IdentityId == identityId))
            .ToListAsync(cancellationToken);

    public void Add(Room room) => db.Rooms.Add(room);
}

internal sealed class IdentityRepository(NexusDbContext db) : IIdentityRepository
{
    public Task<PlayerIdentity?> FindAsync(IdentityId id, CancellationToken cancellationToken = default) =>
        db.Identities.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<PlayerIdentity?> FindHostAsync(CancellationToken cancellationToken = default) =>
        db.Identities.FirstOrDefaultAsync(i => i.IsHost, cancellationToken);

    public async Task<IReadOnlyList<PlayerIdentity>> ListPlayersAsync(CancellationToken cancellationToken = default) =>
        await db.Identities.Where(i => !i.IsHost).OrderByDescending(i => i.LastSeenAt).ToListAsync(cancellationToken);

    public void Add(PlayerIdentity identity) => db.Identities.Add(identity);
}

internal sealed class AuditLog(NexusDbContext db) : IAuditLog
{
    public void Record(AuditEntry entry) => db.AuditEntries.Add(entry);

    public async Task<IReadOnlyList<AuditEntry>> ListAsync(CampaignId? campaignId, int take, CancellationToken cancellationToken = default)
    {
        var query = db.AuditEntries.AsNoTracking();
        if (campaignId is { } id)
        {
            query = query.Where(a => a.CampaignId == id);
        }

        return await query.OrderByDescending(a => a.Id).Take(Math.Clamp(take, 1, 500)).ToListAsync(cancellationToken);
    }
}
