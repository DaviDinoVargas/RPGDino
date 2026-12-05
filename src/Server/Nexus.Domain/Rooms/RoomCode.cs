using System.Security.Cryptography;
using Nexus.SharedKernel;

namespace Nexus.Domain.Rooms;

/// <summary>
/// Código de acesso não previsível (8 símbolos de um alfabeto sem caracteres ambíguos,
/// ~39 bits de entropia). Exibido como XXXX-XXXX.
/// </summary>
public sealed record RoomCode
{
    public const int Length = 8;
    public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    private RoomCode(string value) => Value = value;

    public string Value { get; }

    public string Display => $"{Value[..4]}-{Value[4..]}";

    public static RoomCode Generate()
    {
        Span<char> chars = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
        {
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return new RoomCode(new string(chars));
    }

    public static bool TryParse(string? input, out RoomCode? code)
    {
        code = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var normalized = new string([.. input.Where(c => c is not ('-' or ' ')).Select(char.ToUpperInvariant)]);
        if (normalized.Length != Length || normalized.Any(c => !Alphabet.Contains(c, StringComparison.Ordinal)))
        {
            return false;
        }

        code = new RoomCode(normalized);
        return true;
    }

    public static RoomCode Parse(string input) =>
        TryParse(input, out var code)
            ? code!
            : throw new DomainRuleException("codigo_invalido", "Código de sala inválido.");

    public override string ToString() => Display;
}
