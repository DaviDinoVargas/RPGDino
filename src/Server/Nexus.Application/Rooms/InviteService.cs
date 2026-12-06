using Nexus.Application.Abstractions;
using Nexus.Domain;
using Nexus.SharedKernel;

namespace Nexus.Application.Rooms;

/// <summary>
/// Monta os convites de uma sala. Um código sozinho não localiza o servidor pela internet:
/// cada link combina um endereço alcançável (rede local, Tailscale ou endereço público) com o código.
/// </summary>
public sealed class InviteService(
    IRoomRepository rooms,
    INetworkAddressProvider network,
    IQrCodeRenderer qr,
    IHostSettingsStore settings,
    IServerRuntime runtime)
{
    public async Task<RoomInvite> GetInviteAsync(Guid roomId, CancellationToken cancellationToken = default)
    {
        var room = await rooms.FindAsync(new RoomId(roomId), cancellationToken) ?? throw new NotFoundException("Sala", roomId);
        var path = $"/entrar/{room.AccessCode.Value}";
        var links = new List<InviteLink>();

        if (runtime.ListeningOnLan)
        {
            // Adaptadores virtuais (WSL, Hyper-V) aparecem só nas configurações; no convite confundem o jogador.
            foreach (var address in network.GetAddresses().Where(a => a.Kind != NetworkAddressKind.Virtual))
            {
                var (kind, label) = address.Kind switch
                {
                    NetworkAddressKind.Tailscale => ("tailscale", $"Tailscale ({address.InterfaceName})"),
                    NetworkAddressKind.Lan => ("lan", $"Rede local ({address.InterfaceName})"),
                    _ => ("outro", address.InterfaceName),
                };
                links.Add(Link(kind, label, $"http://{address.Address}:{runtime.Port}{path}"));
            }

            if (settings.Current.PublicAddress is { Length: > 0 } publicAddress)
            {
                var host = publicAddress.Contains("://", StringComparison.Ordinal) ? publicAddress.TrimEnd('/') : $"http://{publicAddress}:{runtime.Port}";
                links.Add(Link("direto", "Endereço público configurado", host + path));
            }
        }

        links.Add(Link("local", "Este computador", $"http://localhost:{runtime.Port}{path}"));
        return new RoomInvite(room.AccessCode.Value, room.AccessCode.Display, runtime.ListeningOnLan, links);
    }

    private InviteLink Link(string kind, string label, string url) => new(kind, label, url, qr.RenderSvg(url));
}
