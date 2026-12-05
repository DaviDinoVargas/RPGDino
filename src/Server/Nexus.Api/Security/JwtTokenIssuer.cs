using System.Globalization;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Nexus.Application.Abstractions;
using Nexus.Domain.Identity;
using Nexus.Domain.Rooms;
using Nexus.Infrastructure.Security;

namespace Nexus.Api.Security;

/// <summary>Emite tokens curtos assinados com a chave local da instalação.</summary>
internal sealed class JwtTokenIssuer(SigningKeyStore keys, TimeProvider clock) : ITokenIssuer
{
    public static readonly TimeSpan IdentityLifetime = TimeSpan.FromHours(12);
    public static readonly TimeSpan RoomLifetime = TimeSpan.FromHours(2);

    private readonly JsonWebTokenHandler _handler = new();

    public static SymmetricSecurityKey SecurityKey(SigningKeyStore keys) => new(keys.Key);

    public AccessToken IssueIdentityToken(PlayerIdentity identity) =>
        Issue(IdentityLifetime, BaseClaims(identity));

    public AccessToken IssueRoomToken(PlayerIdentity identity, Room room, Participant participant)
    {
        var claims = BaseClaims(identity);
        claims.Add(new Claim(NexusClaims.Room, room.Id.ToString()));
        claims.Add(new Claim(NexusClaims.Participant, participant.Id.ToString()));
        claims.Add(new Claim(NexusClaims.RoomRole, participant.Role.ToString()));
        claims.Add(new Claim(NexusClaims.AccessGeneration, participant.AccessGeneration.ToString(CultureInfo.InvariantCulture)));
        return Issue(RoomLifetime, claims);
    }

    private static List<Claim> BaseClaims(PlayerIdentity identity) =>
    [
        new(NexusClaims.Subject, identity.Id.ToString()),
        new(NexusClaims.Name, identity.DisplayName),
        new(NexusClaims.Host, identity.IsHost ? "true" : "false"),
    ];

    private AccessToken Issue(TimeSpan lifetime, List<Claim> claims)
    {
        var now = clock.GetUtcNow();
        var expires = now.Add(lifetime);
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = NexusClaims.Issuer,
            Audience = NexusClaims.Issuer,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(SecurityKey(keys), SecurityAlgorithms.HmacSha256),
        });
        return new AccessToken(token, expires);
    }
}
