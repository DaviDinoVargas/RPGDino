using Nexus.Domain;

namespace Nexus.Application.Abstractions;

/// <summary>Quem está conectado em tempo real. Mantido em memória pelo hub.</summary>
public interface IPresenceTracker
{
    bool IsOnline(RoomId roomId, ParticipantId participantId);

    IReadOnlySet<ParticipantId> OnlineParticipants(RoomId roomId);
}

/// <summary>Informações do servidor em execução, usadas para montar convites.</summary>
public interface IServerRuntime
{
    int Port { get; }

    bool ListeningOnLan { get; }
}

public enum NetworkAddressKind
{
    Lan,
    Tailscale,
    Other,

    /// <summary>Adaptador virtual (WSL, Hyper-V, Docker, VMs): raramente alcançável pelos jogadores.</summary>
    Virtual,
}

public sealed record NetworkAddress(string Address, NetworkAddressKind Kind, string InterfaceName);

public interface INetworkAddressProvider
{
    IReadOnlyList<NetworkAddress> GetAddresses();
}

public interface IQrCodeRenderer
{
    string RenderSvg(string content);
}
