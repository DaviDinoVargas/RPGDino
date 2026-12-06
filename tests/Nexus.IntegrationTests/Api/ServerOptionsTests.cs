using Nexus.Api.Hosting;
using Nexus.Application.Abstractions;

namespace Nexus.IntegrationTests.Api;

public sealed class ServerOptionsTests
{
    [Fact]
    public void NewInstallation_ListensOnlyOnThisComputer()
    {
        var settings = new HostSettings();

        Assert.False(settings.ListenOnLan);
        Assert.Equal("http://127.0.0.1:47110", ServerOptions.ListenUrl(settings, portOverride: null));
    }

    [Fact]
    public void LanEnabled_ListensOnAllInterfaces()
    {
        var settings = new HostSettings { ListenOnLan = true };

        Assert.Equal("http://0.0.0.0:5000", ServerOptions.ListenUrl(settings, portOverride: 5000));
    }
}
