using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Nexus.Application.Abstractions;
using Nexus.Domain;

namespace Nexus.Api.Realtime;

/// <summary>Conexões ativas por sala. Também permite encerrar à força as conexões de quem perdeu o acesso.</summary>
public sealed class ConnectionRegistry : IPresenceTracker
{
    private readonly ConcurrentDictionary<string, Connection> _connections = new();
    private readonly ConcurrentDictionary<string, (IdentityId Identity, HubCallerContext Context)> _identities = new();

    /// <summary>Registra toda conexão autenticada para permitir a revogação global da identidade.</summary>
    public void Track(string connectionId, IdentityId identityId, HubCallerContext context) =>
        _identities[connectionId] = (identityId, context);

    public void AbortIdentity(IdentityId identityId)
    {
        foreach (var entry in _identities.Values.Where(e => e.Identity == identityId).ToList())
        {
            entry.Context.Abort();
        }
    }

    public bool Register(string connectionId, RoomId roomId, ParticipantId participantId, HubCallerContext context)
    {
        var wasOnline = IsOnline(roomId, participantId);
        _connections[connectionId] = new Connection(roomId, participantId, context);
        return !wasOnline;
    }

    /// <summary>Remove a conexão e informa se o participante ficou sem nenhuma conexão.</summary>
    public (RoomId RoomId, ParticipantId ParticipantId, bool WentOffline)? Unregister(string connectionId)
    {
        _identities.TryRemove(connectionId, out _);
        if (!_connections.TryRemove(connectionId, out var connection))
        {
            return null;
        }

        return (connection.RoomId, connection.ParticipantId, !IsOnline(connection.RoomId, connection.ParticipantId));
    }

    public bool IsOnline(RoomId roomId, ParticipantId participantId) =>
        _connections.Values.Any(c => c.RoomId == roomId && c.ParticipantId == participantId);

    public IReadOnlySet<ParticipantId> OnlineParticipants(RoomId roomId) =>
        _connections.Values.Where(c => c.RoomId == roomId).Select(c => c.ParticipantId).ToHashSet();

    public void Abort(RoomId roomId, Func<ParticipantId, bool> predicate)
    {
        foreach (var connection in _connections.Values.Where(c => c.RoomId == roomId && predicate(c.ParticipantId)).ToList())
        {
            connection.Context.Abort();
        }
    }

    private sealed record Connection(RoomId RoomId, ParticipantId ParticipantId, HubCallerContext Context);
}
