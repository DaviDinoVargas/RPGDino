using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Nexus.Domain;
using Nexus.Domain.Auditing;
using Nexus.Domain.Campaigns;
using Nexus.Domain.Identity;
using Nexus.Domain.Rooms;

namespace Nexus.Infrastructure.Persistence;

public sealed class NexusDbContext(DbContextOptions<NexusDbContext> options) : DbContext(options)
{
    public DbSet<Campaign> Campaigns => Set<Campaign>();

    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<PlayerIdentity> Identities => Set<PlayerIdentity>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<OperationRecord> Operations => Set<OperationRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NexusDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // O SQLite não ordena DateTimeOffset nativamente; o formato binário preserva ordem e fuso.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
        configurationBuilder.Properties<CampaignId>().HaveConversion<CampaignIdConverter>();
        configurationBuilder.Properties<RoomId>().HaveConversion<RoomIdConverter>();
        configurationBuilder.Properties<ParticipantId>().HaveConversion<ParticipantIdConverter>();
        configurationBuilder.Properties<IdentityId>().HaveConversion<IdentityIdConverter>();
    }

    private sealed class CampaignIdConverter() : ValueConverter<CampaignId, Guid>(v => v.Value, v => new CampaignId(v));

    private sealed class RoomIdConverter() : ValueConverter<RoomId, Guid>(v => v.Value, v => new RoomId(v));

    private sealed class ParticipantIdConverter() : ValueConverter<ParticipantId, Guid>(v => v.Value, v => new ParticipantId(v));

    private sealed class IdentityIdConverter() : ValueConverter<IdentityId, Guid>(v => v.Value, v => new IdentityId(v));
}
