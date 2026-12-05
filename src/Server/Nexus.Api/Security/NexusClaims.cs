using System.Security.Claims;
using Nexus.Application.Abstractions;
using Nexus.Domain;

namespace Nexus.Api.Security;

public static class NexusClaims
{
    public const string Issuer = "nexus-tabletop";
    public const string Subject = "sub";
    public const string Name = "name";
    public const string Host = "nexus:host";
    public const string Room = "nexus:room";
    public const string Participant = "nexus:participant";
    public const string AccessGeneration = "nexus:gen";
    public const string RoomRole = "nexus:role";

    public const string HostPolicy = "Anfitriao";

    public static Actor ToActor(this ClaimsPrincipal user)
    {
        var subject = user.FindFirstValue(Subject);
        if (!Guid.TryParse(subject, out var id))
        {
            throw new AuthenticationFailedException();
        }

        return new Actor(new IdentityId(id), user.HasClaim(Host, "true"));
    }

    public static RoomId? RoomScope(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(Room), out var id) ? new RoomId(id) : null;
}
