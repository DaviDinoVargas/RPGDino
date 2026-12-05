using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nexus.Api.Hosting;

namespace Nexus.IntegrationTests.Api;

public sealed class ParentProcessTests
{
    [Fact]
    public async Task Server_StopsWhenParentProcessExits()
    {
        using var parent = Process.Start(new ProcessStartInfo("dotnet", "--version") { RedirectStandardOutput = true })!;
        await parent.WaitForExitAsync(TestContext.Current.CancellationToken);

        await using var factory = new NexusApiFactory().WithWebHostBuilder(b => b.UseSetting(ServerOptions.ParentPid, parent.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        using var _ = factory.CreateClient();
        var lifetime = factory.Services.GetRequiredService<IHostApplicationLifetime>();

        await Task.WhenAny(Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken), WhenStopping(lifetime));

        Assert.True(lifetime.ApplicationStopping.IsCancellationRequested);
    }

    private static Task WhenStopping(IHostApplicationLifetime lifetime)
    {
        var tcs = new TaskCompletionSource();
        lifetime.ApplicationStopping.Register(() => tcs.TrySetResult());
        return tcs.Task;
    }
}
