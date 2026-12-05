using System.Net;
using Nexus.Application.Abstractions;
using Nexus.Infrastructure.Network;

namespace Nexus.UnitTests.Network;

public sealed class NetworkClassificationTests
{
    [Theory]
    [InlineData("192.168.0.9", "Ethernet", "Intel(R) Ethernet Connection", NetworkAddressKind.Lan)]
    [InlineData("10.0.0.5", "Wi-Fi", "Intel(R) Wi-Fi 6", NetworkAddressKind.Lan)]
    [InlineData("100.101.102.103", "Tailscale", "Tailscale Tunnel", NetworkAddressKind.Tailscale)]
    [InlineData("100.101.102.103", "Ethernet", "Modem da operadora", NetworkAddressKind.Other)]
    [InlineData("172.19.160.1", "vEthernet (WSL (Hyper-V firewall))", "Hyper-V Virtual Ethernet Adapter", NetworkAddressKind.Virtual)]
    [InlineData("192.168.56.1", "Ethernet 2", "VirtualBox Host-Only Ethernet Adapter", NetworkAddressKind.Virtual)]
    [InlineData("8.8.4.4", "Ethernet", "Placa", NetworkAddressKind.Other)]
    public void Classify_IdentifiesHowPlayersCanReachTheHost(string ip, string name, string description, NetworkAddressKind expected)
    {
        Assert.Equal(expected, NetworkAddressProvider.Classify(IPAddress.Parse(ip), name, description));
    }
}
