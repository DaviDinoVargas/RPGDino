using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Auditing;
using Nexus.Domain.Identity;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class IdentityConfiguration : IEntityTypeConfiguration<PlayerIdentity>
{
    public void Configure(EntityTypeBuilder<PlayerIdentity> builder)
    {
        builder.ToTable("Identities");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.DisplayName).HasMaxLength(PlayerIdentity.DisplayNameMaxLength).IsRequired();
        builder.Property(i => i.SecretHash).HasMaxLength(256).IsRequired();
        builder.Property(i => i.Version).IsConcurrencyToken();
        builder.HasIndex(i => i.IsHost);
        builder.Ignore(i => i.IsRevoked);
        builder.Ignore(i => i.DomainEvents);
    }
}

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Action).HasMaxLength(80).IsRequired();
        builder.Property(a => a.TargetType).HasMaxLength(40).IsRequired();
        builder.Property(a => a.TargetId).HasMaxLength(64).IsRequired();
        builder.Property(a => a.Details).HasMaxLength(2000);
        builder.HasIndex(a => new { a.CampaignId, a.OccurredAt });
    }
}

internal sealed class OperationRecordConfiguration : IEntityTypeConfiguration<OperationRecord>
{
    public void Configure(EntityTypeBuilder<OperationRecord> builder)
    {
        builder.ToTable("Operations");
        builder.HasKey(o => new { o.ActorId, o.OperationId });
        builder.Property(o => o.Operation).HasMaxLength(80).IsRequired();
        builder.Property(o => o.ResultJson).IsRequired();
        builder.HasIndex(o => o.ProcessedAt);
    }
}
