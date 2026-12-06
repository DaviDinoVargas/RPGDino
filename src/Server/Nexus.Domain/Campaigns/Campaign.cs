using Nexus.SharedKernel;

namespace Nexus.Domain.Campaigns;

public enum CampaignStatus
{
    Active = 0,
    Archived = 1,
}

/// <summary>
/// Campanha: unidade de isolamento de todos os dados de jogo do mestre.
/// O sistema de regras é apenas um rótulo nesta fase; o motor de regras chega na Fase 3.
/// </summary>
public sealed class Campaign : AggregateRoot<CampaignId>
{
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 4000;
    public const int SystemMaxLength = 80;
    public const int SettingMaxLength = 120;
    public const int StoryMaxLength = 20000;

    private Campaign()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string GameSystem { get; private set; } = string.Empty;

    public string Setting { get; private set; } = string.Empty;

    public string Story { get; private set; } = string.Empty;

    /// <summary>Caminho relativo da capa dentro da pasta de recursos da campanha.</summary>
    public string? CoverImagePath { get; private set; }

    public CampaignStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Campaign Create(CampaignDetails details, DateTimeOffset now)
    {
        var campaign = new Campaign
        {
            Id = CampaignId.New(),
            Status = CampaignStatus.Active,
            CreatedAt = now,
        };
        campaign.Apply(details, now);
        campaign.Raise(new CampaignCreated(campaign.Id, campaign.Name, now));
        return campaign;
    }

    public void UpdateDetails(CampaignDetails details, DateTimeOffset now)
    {
        EnsureActive();
        Apply(details, now);
        Touch();
    }

    public void SetCoverImage(string? relativePath, DateTimeOffset now)
    {
        EnsureActive();
        CoverImagePath = relativePath;
        UpdatedAt = now;
        Touch();
    }

    public void Archive(DateTimeOffset now)
    {
        if (Status == CampaignStatus.Archived)
        {
            return;
        }

        Status = CampaignStatus.Archived;
        UpdatedAt = now;
        Touch();
        Raise(new CampaignArchived(Id, now));
    }

    public void Restore(DateTimeOffset now)
    {
        if (Status == CampaignStatus.Active)
        {
            return;
        }

        Status = CampaignStatus.Active;
        UpdatedAt = now;
        Touch();
    }

    /// <summary>Cria uma cópia independente com novo identificador.</summary>
    public Campaign Duplicate(string newName, DateTimeOffset now)
    {
        var copy = Create(
            new CampaignDetails(newName, Description, GameSystem, Setting, Story),
            now);
        copy.CoverImagePath = CoverImagePath;
        return copy;
    }

    private void Apply(CampaignDetails details, DateTimeOffset now)
    {
        Name = Guard.Text(details.Name, "nome", NameMaxLength);
        Description = Guard.Text(details.Description, "descrição", DescriptionMaxLength, required: false);
        GameSystem = Guard.Text(details.GameSystem, "sistema", SystemMaxLength, required: false);
        Setting = Guard.Text(details.Setting, "ambientação", SettingMaxLength, required: false);
        Story = Guard.Text(details.Story, "história", StoryMaxLength, required: false);
        UpdatedAt = now;
    }

    private void EnsureActive()
    {
        if (Status == CampaignStatus.Archived)
        {
            throw new DomainRuleException("campanha_arquivada", "Restaure a campanha antes de editá-la.");
        }
    }
}

public sealed record CampaignDetails(
    string Name,
    string? Description = null,
    string? GameSystem = null,
    string? Setting = null,
    string? Story = null);

public sealed record CampaignCreated(CampaignId CampaignId, string Name, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record CampaignArchived(CampaignId CampaignId, DateTimeOffset OccurredAt) : IDomainEvent;
