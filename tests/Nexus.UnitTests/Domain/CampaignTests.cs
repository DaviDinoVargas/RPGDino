using Nexus.Domain.Campaigns;
using Nexus.SharedKernel;

namespace Nexus.UnitTests.Domain;

public sealed class CampaignTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_TrimsFieldsAndRaisesEvent()
    {
        var campaign = Campaign.Create(new CampaignDetails("  Ecos do Abismo  ", "Uma campanha", "Sistema próprio"), Now);

        Assert.Equal("Ecos do Abismo", campaign.Name);
        Assert.Equal(CampaignStatus.Active, campaign.Status);
        Assert.Single(campaign.DomainEvents.OfType<CampaignCreated>());
    }

    [Fact]
    public void Create_WithoutName_Throws()
    {
        var ex = Assert.Throws<DomainRuleException>(() => Campaign.Create(new CampaignDetails("   "), Now));
        Assert.Equal("campo_obrigatorio", ex.Code);
    }

    [Fact]
    public void ArchivedCampaign_CannotBeEdited_UntilRestored()
    {
        var campaign = Campaign.Create(new CampaignDetails("Maré de Cinzas"), Now);
        campaign.Archive(Now);

        Assert.Throws<DomainRuleException>(() => campaign.UpdateDetails(new CampaignDetails("Outro"), Now));

        campaign.Restore(Now);
        campaign.UpdateDetails(new CampaignDetails("Outro"), Now);
        Assert.Equal("Outro", campaign.Name);
    }

    [Fact]
    public void Duplicate_CreatesIndependentCopy()
    {
        var original = Campaign.Create(new CampaignDetails("Original", "Desc", "D20", "Fantasia", "História"), Now);

        var copy = original.Duplicate("Cópia", Now);

        Assert.NotEqual(original.Id, copy.Id);
        Assert.Equal("Cópia", copy.Name);
        Assert.Equal("História", copy.Story);
    }

    [Fact]
    public void EnsureVersion_DetectsStaleClient()
    {
        var campaign = Campaign.Create(new CampaignDetails("Versão"), Now);
        campaign.UpdateDetails(new CampaignDetails("Versão 2"), Now);

        Assert.Throws<ConcurrencyConflictException>(() => campaign.EnsureVersion(0));
        campaign.EnsureVersion(1);
    }
}
