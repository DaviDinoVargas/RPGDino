using System.Globalization;
using Nexus.Application.Rooms;

namespace Nexus.Api.Endpoints;

/// <summary>
/// Cabeçalhos de comando: Idempotency-Key identifica a operação (reenvio seguro) e
/// X-Expected-Version informa a versão do estado sobre a qual o cliente agiu.
/// </summary>
internal static class CommandHeaders
{
    public const string IdempotencyKey = "Idempotency-Key";
    public const string ExpectedVersion = "X-Expected-Version";

    public static CommandOptions ToCommandOptions(this HttpRequest request)
    {
        Guid? operationId = Guid.TryParse(request.Headers[IdempotencyKey], out var op) ? op : null;
        long? version = long.TryParse(request.Headers[ExpectedVersion], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
        return new CommandOptions(operationId, version);
    }
}
