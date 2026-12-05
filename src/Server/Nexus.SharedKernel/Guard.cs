namespace Nexus.SharedKernel;

/// <summary>Verificações de invariantes simples.</summary>
public static class Guard
{
    public static string Text(string? value, string field, int maxLength, bool required = true)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (required && trimmed.Length == 0)
        {
            throw new DomainRuleException("campo_obrigatorio", $"O campo '{field}' é obrigatório.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainRuleException("campo_muito_longo", $"O campo '{field}' aceita no máximo {maxLength} caracteres.");
        }

        return trimmed;
    }

    public static int Range(int value, string field, int min, int max)
    {
        if (value < min || value > max)
        {
            throw new DomainRuleException("valor_fora_do_intervalo", $"O campo '{field}' deve estar entre {min} e {max}.");
        }

        return value;
    }
}
