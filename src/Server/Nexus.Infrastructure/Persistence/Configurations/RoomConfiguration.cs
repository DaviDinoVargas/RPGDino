using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Campaigns;
using Nexus.Domain.Rooms;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).HasMaxLength(Room.NameMaxLength).IsRequired();
        builder.Property(r => r.AccessCode)
            .HasConversion(code => code.Value, value => RoomCode.Parse(value))
            .HasMaxLength(RoomCode.Length)
            .IsRequired();
        builder.HasIndex(r => r.AccessCode).IsUnique();
        builder.Property(r => r.PasswordHash).HasMaxLength(256);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(r => r.Visibility).HasConversion<string>().HasMaxLength(16);
        builder.Property(r => r.Version).IsConcurrencyToken();
        builder.HasOne<Campaign>().WithMany().HasForeignKey(r => r.CampaignId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(r => r.CampaignId);

        builder.HasMany(r => r.Participants).WithOne().HasForeignKey(p => p.RoomId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Participants).HasField("_participants").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(r => r.DomainEvents);
        builder.Ignore(r => r.HasPassword);
        builder.Ignore(r => r.ApprovedPlayers);
    }
}

internal sealed class ParticipantConfiguration : IEntityTypeConfiguration<Participant>
{
    public void Configure(EntityTypeBuilder<Participant> builder)
    {
        builder.ToTable("Participants");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.DisplayName).HasMaxLength(40).IsRequired();
        builder.Property(p => p.Role).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(p => new { p.RoomId, p.IdentityId }).IsUnique();
        builder.HasIndex(p => p.IdentityId);
        builder.Ignore(p => p.HasAccess);

        builder.OwnsMany(p => p.PermissionOverrides, overrides =>
        {
            overrides.ToJson();
        });
        builder.Navigation(p => p.PermissionOverrides).HasField("_permissionOverrides").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
