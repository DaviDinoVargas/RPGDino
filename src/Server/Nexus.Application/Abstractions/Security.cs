using Nexus.Domain;
using Nexus.Domain.Identity;
using Nexus.Domain.Rooms;

namespace Nexus.Application.Abstractions;

/// <summary>Quem está executando a operação. Extraído do token, mas as permissões são reavaliadas no servidor.</summary>
public sealed record Actor(IdentityId Id, bool IsHost);

/// <summary>Hash lento e com sal para senhas de sala e segredos de identidade.</summary>
public interface ISecretHasher
{
    string Hash(string secret);

    bool Verify(string secret, string hash);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public interface ITokenIssuer
{
    AccessToken IssueIdentityToken(PlayerIdentity identity);

    AccessToken IssueRoomToken(PlayerIdentity identity, Room room, Participant participant);
}

/// <summary>Credenciais ausentes, inválidas ou revogadas.</summary>
public sealed class AuthenticationFailedException(string message = "Credenciais inválidas.") : Exception(message);
