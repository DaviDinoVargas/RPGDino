using System.Security.Cryptography;
using Nexus.Infrastructure.Storage;

namespace Nexus.Infrastructure.Security;

/// <summary>
/// Chave de assinatura dos tokens, gerada na primeira execução e guardada em Settings/signing.key.
/// Apagar o arquivo invalida todas as sessões emitidas.
/// </summary>
public sealed class SigningKeyStore
{
    private const int KeySize = 64;

    public SigningKeyStore(NexusPaths paths)
    {
        var file = Path.Combine(paths.Settings, "signing.key");
        if (File.Exists(file))
        {
            var existing = File.ReadAllBytes(file);
            if (existing.Length == KeySize)
            {
                Key = existing;
                return;
            }
        }

        Key = RandomNumberGenerator.GetBytes(KeySize);
        File.WriteAllBytes(file, Key);
    }

    public byte[] Key { get; }
}
