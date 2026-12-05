namespace Nexus.SharedKernel;

/// <summary>Violação de uma regra de negócio. Mapeada para 409/422 na API.</summary>
public class DomainRuleException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>O cliente agiu sobre uma versão desatualizada do estado.</summary>
public sealed class ConcurrencyConflictException(string aggregate, long expected, long actual)
    : DomainRuleException("conflito_de_versao", $"{aggregate}: versão esperada {expected}, versão atual {actual}.")
{
    public long ExpectedVersion { get; } = expected;

    public long ActualVersion { get; } = actual;
}

/// <summary>Recurso inexistente ou não visível para o solicitante.</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} '{key}' não encontrado.")
{
    public string Resource { get; } = resource;
}

/// <summary>O solicitante não possui permissão para a operação.</summary>
public sealed class ForbiddenException(string message = "Operação não permitida.") : Exception(message);
