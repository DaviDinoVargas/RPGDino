using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Nexus.Application.Abstractions;

namespace Nexus.Infrastructure.Network;

/// <summary>Lista os endereços IPv4 ativos do computador do mestre e identifica redes Tailscale.</summary>
public sealed class NetworkAddressProvider : INetworkAddressProvider
{
    public IReadOnlyList<NetworkAddress> GetAddresses()
    {
        var result = new List<NetworkAddress>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            foreach (var unicast in nic.GetIPProperties().UnicastAddresses)
            {
                var ip = unicast.Address;
                if (ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip) || IsLinkLocal(ip))
                {
                    continue;
                }

                result.Add(new NetworkAddress(ip.ToString(), Classify(ip, nic.Name, nic.Description), nic.Name));
            }
        }

        return [.. result.OrderBy(a => a.Kind).ThenBy(a => a.Address, StringComparer.Ordinal)];
    }

    private static readonly string[] VirtualMarkers = ["vEthernet", "Hyper-V", "WSL", "Docker", "VirtualBox", "VMware", "Virtual Adapter"];

    public static NetworkAddressKind Classify(IPAddress ip, string name, string description)
    {
        ArgumentNullException.ThrowIfNull(ip);
        if (VirtualMarkers.Any(m => name.Contains(m, StringComparison.OrdinalIgnoreCase) || description.Contains(m, StringComparison.OrdinalIgnoreCase)))
        {
            return NetworkAddressKind.Virtual;
        }

        var b = ip.GetAddressBytes();
        var tailscaleRange = b[0] == 100 && b[1] >= 64 && b[1] <= 127; // 100.64.0.0/10 (CGNAT usado pelo Tailscale)
        if (tailscaleRange && (name.Contains("tailscale", StringComparison.OrdinalIgnoreCase)
            || description.Contains("tailscale", StringComparison.OrdinalIgnoreCase)))
        {
            return NetworkAddressKind.Tailscale;
        }

        var isPrivate = b[0] == 10
            || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
            || (b[0] == 192 && b[1] == 168);
        return isPrivate ? NetworkAddressKind.Lan : NetworkAddressKind.Other;
    }

    private static bool IsLinkLocal(IPAddress ip)
    {
        var b = ip.GetAddressBytes();
        return b[0] == 169 && b[1] == 254;
    }
}
