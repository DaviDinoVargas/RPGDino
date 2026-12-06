using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nexus.Application.Abstractions;
using Nexus.Domain;

namespace Nexus.Infrastructure.Persistence;

internal sealed class OperationLog(NexusDbContext db, TimeProvider clock) : IOperationLog
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<T?> FindResultAsync<T>(Guid operationId, IdentityId actor, CancellationToken cancellationToken = default)
        where T : class
    {
        var record = await db.Operations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.OperationId == operationId && o.ActorId == actor.Value, cancellationToken);
        return record is null ? null : JsonSerializer.Deserialize<T>(record.ResultJson, Json);
    }

    public void Record<T>(Guid operationId, IdentityId actor, string operation, T result)
        where T : class =>
        db.Operations.Add(new OperationRecord
        {
            OperationId = operationId,
            ActorId = actor.Value,
            Operation = operation,
            ResultJson = JsonSerializer.Serialize(result, Json),
            ProcessedAt = clock.GetUtcNow(),
        });
}
