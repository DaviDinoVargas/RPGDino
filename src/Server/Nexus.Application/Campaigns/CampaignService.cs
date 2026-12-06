using FluentValidation;
using Nexus.Application.Abstractions;
using Nexus.Application.Common;
using Nexus.Domain;
using Nexus.Domain.Auditing;
using Nexus.Domain.Campaigns;
using Nexus.Domain.Rooms;
using Nexus.SharedKernel;

namespace Nexus.Application.Campaigns;

public sealed record SaveCampaignRequest(
    string Name,
    string? Description,
    string? GameSystem,
    string? Setting,
    string? Story,
    long? ExpectedVersion = null);

public sealed record DuplicateCampaignRequest(string? Name);

public sealed record CampaignSummary(
    Guid Id,
    string Name,
    string GameSystem,
    string Setting,
    CampaignStatus Status,
    bool HasCover,
    DateTimeOffset UpdatedAt,
    int RoomCount,
    long Version);

public sealed record CampaignView(
    Guid Id,
    string Name,
    string Description,
    string GameSystem,
    string Setting,
    string Story,
    CampaignStatus Status,
    bool HasCover,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    long Version);

public sealed record DashboardRoom(
    Guid Id,
    string Name,
    RoomStatus Status,
    string AccessCode,
    int ApprovedPlayers,
    int MaxPlayers,
    int PendingRequests);

public sealed record DashboardActivity(DateTimeOffset OccurredAt, string Action, string TargetType, string? Details);

public sealed record CampaignDashboard(CampaignView Campaign, IReadOnlyList<DashboardRoom> Rooms, IReadOnlyList<DashboardActivity> RecentActivity);

public sealed class SaveCampaignValidator : AbstractValidator<SaveCampaignRequest>
{
    public SaveCampaignValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Campaign.NameMaxLength);
        RuleFor(r => r.Description).MaximumLength(Campaign.DescriptionMaxLength);
        RuleFor(r => r.GameSystem).MaximumLength(Campaign.SystemMaxLength);
        RuleFor(r => r.Setting).MaximumLength(Campaign.SettingMaxLength);
        RuleFor(r => r.Story).MaximumLength(Campaign.StoryMaxLength);
    }
}

/// <summary>Casos de uso de campanhas. Todas as operações exigem o mestre (verificado na API).</summary>
public sealed class CampaignService(
    ICampaignRepository campaigns,
    IRoomRepository rooms,
    IAuditLog audit,
    ICampaignFileStore files,
    IUnitOfWork unitOfWork,
    IValidator<SaveCampaignRequest> validator,
    TimeProvider clock)
{
    public async Task<IReadOnlyList<CampaignSummary>> ListAsync(bool includeArchived, CancellationToken cancellationToken = default)
    {
        var list = await campaigns.ListAsync(includeArchived, cancellationToken);
        var result = new List<CampaignSummary>(list.Count);
        foreach (var c in list)
        {
            var roomCount = (await rooms.ListByCampaignAsync(c.Id, cancellationToken)).Count;
            result.Add(new CampaignSummary(c.Id.Value, c.Name, c.GameSystem, c.Setting, c.Status, c.CoverImagePath is not null, c.UpdatedAt, roomCount, c.Version));
        }

        return result;
    }

    public async Task<CampaignView> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        ToView(await LoadAsync(id, cancellationToken));

    public async Task<CampaignView> CreateAsync(Actor actor, SaveCampaignRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var now = clock.GetUtcNow();
        var campaign = Campaign.Create(ToDetails(request), now);
        campaigns.Add(campaign);
        audit.Record(AuditEntry.Record(actor.Id, "campanha.criar", "campanha", campaign.Id.ToString(), now, campaign.Id, campaign.Name));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToView(campaign);
    }

    public async Task<CampaignView> UpdateAsync(Actor actor, Guid id, SaveCampaignRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var campaign = await LoadAsync(id, cancellationToken);
        campaign.EnsureVersion(request.ExpectedVersion);
        var now = clock.GetUtcNow();
        campaign.UpdateDetails(ToDetails(request), now);
        audit.Record(AuditEntry.Record(actor.Id, "campanha.editar", "campanha", campaign.Id.ToString(), now, campaign.Id));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToView(campaign);
    }

    public Task<CampaignView> ArchiveAsync(Actor actor, Guid id, CancellationToken cancellationToken = default) =>
        ChangeAsync(actor, id, "campanha.arquivar", (c, now) => c.Archive(now), cancellationToken);

    public Task<CampaignView> RestoreAsync(Actor actor, Guid id, CancellationToken cancellationToken = default) =>
        ChangeAsync(actor, id, "campanha.restaurar", (c, now) => c.Restore(now), cancellationToken);

    public async Task<CampaignView> DuplicateAsync(Actor actor, Guid id, DuplicateCampaignRequest request, CancellationToken cancellationToken = default)
    {
        var original = await LoadAsync(id, cancellationToken);
        var name = string.IsNullOrWhiteSpace(request.Name) ? $"{original.Name} (cópia)" : request.Name;
        if (name.Length > Campaign.NameMaxLength)
        {
            name = name[..Campaign.NameMaxLength];
        }

        var now = clock.GetUtcNow();
        var copy = original.Duplicate(name, now);
        files.CopyCampaignFiles(original.Id, copy.Id);
        if (original.CoverImagePath is { } cover)
        {
            copy.SetCoverImage(cover.Replace(original.Id.ToString(), copy.Id.ToString(), StringComparison.Ordinal), now);
        }

        campaigns.Add(copy);
        audit.Record(AuditEntry.Record(actor.Id, "campanha.duplicar", "campanha", copy.Id.ToString(), now, copy.Id, $"origem {original.Id}"));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToView(copy);
    }

    public async Task<CampaignView> SetCoverAsync(Actor actor, Guid id, byte[] content, CancellationToken cancellationToken = default)
    {
        if (content.Length == 0 || content.Length > ImageSignature.MaxCoverBytes)
        {
            throw new DomainRuleException("arquivo_invalido", "A capa deve ter até 5 MB.");
        }

        var extension = ImageSignature.DetectExtension(content)
            ?? throw new DomainRuleException("formato_invalido", "Envie uma imagem PNG, JPEG ou WebP.");
        var campaign = await LoadAsync(id, cancellationToken);
        var path = await files.SaveCoverAsync(campaign.Id, content, extension, cancellationToken);
        var now = clock.GetUtcNow();
        campaign.SetCoverImage(path, now);
        audit.Record(AuditEntry.Record(actor.Id, "campanha.capa", "campanha", campaign.Id.ToString(), now, campaign.Id));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToView(campaign);
    }

    public async Task<(Stream Content, string ContentType)?> OpenCoverAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var campaign = await LoadAsync(id, cancellationToken);
        if (campaign.CoverImagePath is not { } path || files.OpenRead(path) is not { } stream)
        {
            return null;
        }

        return (stream, ImageSignature.ContentType(Path.GetExtension(path)));
    }

    public async Task<CampaignDashboard> DashboardAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var campaign = await LoadAsync(id, cancellationToken);
        var roomList = await rooms.ListByCampaignAsync(campaign.Id, cancellationToken);
        var activity = await audit.ListAsync(campaign.Id, 10, cancellationToken);
        return new CampaignDashboard(
            ToView(campaign),
            [.. roomList.Select(r => new DashboardRoom(
                r.Id.Value,
                r.Name,
                r.Status,
                r.AccessCode.Display,
                r.ApprovedPlayers,
                r.MaxPlayers,
                r.Participants.Count(p => p.Status == ParticipantStatus.Pending)))],
            [.. activity.Select(a => new DashboardActivity(a.OccurredAt, a.Action, a.TargetType, a.Details))]);
    }

    private async Task<CampaignView> ChangeAsync(Actor actor, Guid id, string action, Action<Campaign, DateTimeOffset> change, CancellationToken cancellationToken)
    {
        var campaign = await LoadAsync(id, cancellationToken);
        var now = clock.GetUtcNow();
        change(campaign, now);
        audit.Record(AuditEntry.Record(actor.Id, action, "campanha", campaign.Id.ToString(), now, campaign.Id));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToView(campaign);
    }

    private async Task<Campaign> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        await campaigns.FindAsync(new CampaignId(id), cancellationToken) ?? throw new NotFoundException("Campanha", id);

    private static CampaignDetails ToDetails(SaveCampaignRequest r) => new(r.Name, r.Description, r.GameSystem, r.Setting, r.Story);

    private static CampaignView ToView(Campaign c) => new(
        c.Id.Value, c.Name, c.Description, c.GameSystem, c.Setting, c.Story, c.Status,
        c.CoverImagePath is not null, c.CreatedAt, c.UpdatedAt, c.Version);
}
