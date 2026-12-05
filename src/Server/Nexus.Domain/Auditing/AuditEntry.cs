namespace Nexus.Domain.Auditing;

/// <summary>Registro imutável de uma ação administrativa do mestre.</summary>
public sealed class AuditEntry
{
    private AuditEntry()
    {
    }

    public long Id { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public IdentityId ActorId { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public string TargetType { get; private set; } = string.Empty;

    public string TargetId { get; private set; } = string.Empty;

    public string? Details { get; private set; }

    public CampaignId? CampaignId { get; private set; }

    public static AuditEntry Record(
        IdentityId actor,
        string action,
        string targetType,
        string targetId,
        DateTimeOffset now,
        CampaignId? campaignId = null,
        string? details = null) =>
        new()
        {
            ActorId = actor,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            OccurredAt = now,
            CampaignId = campaignId,
            Details = details,
        };
}
