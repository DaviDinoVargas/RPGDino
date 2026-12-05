using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexus.Domain.Campaigns;

namespace Nexus.Infrastructure.Persistence.Configurations;

internal sealed class CampaignConfiguration : IEntityTypeConfiguration<Campaign>
{
    public void Configure(EntityTypeBuilder<Campaign> builder)
    {
        builder.ToTable("Campaigns");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).HasMaxLength(Campaign.NameMaxLength).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(Campaign.DescriptionMaxLength);
        builder.Property(c => c.GameSystem).HasMaxLength(Campaign.SystemMaxLength);
        builder.Property(c => c.Setting).HasMaxLength(Campaign.SettingMaxLength);
        builder.Property(c => c.Story).HasMaxLength(Campaign.StoryMaxLength);
        builder.Property(c => c.CoverImagePath).HasMaxLength(260);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(c => c.Version).IsConcurrencyToken();
        builder.HasIndex(c => c.Status);
        builder.Ignore(c => c.DomainEvents);
    }
}
