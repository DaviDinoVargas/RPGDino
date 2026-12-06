namespace Nexus.Infrastructure.Persistence;

/// <summary>Resultado gravado de um comando idempotente.</summary>
public sealed class OperationRecord
{
    public Guid OperationId { get; set; }

    public Guid ActorId { get; set; }

    public string Operation { get; set; } = string.Empty;

    public string ResultJson { get; set; } = string.Empty;

    public DateTimeOffset ProcessedAt { get; set; }
}
