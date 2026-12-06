using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Nexus.Api.Hosting;

namespace Nexus.IntegrationTests.Api;

public sealed class ParentProcessTests
{
    [Fact]
    public async Task Watchdog_StopsServerWhenParentProcessExits()
    {
        using var parent = Process.Start(new ProcessStartInfo("dotnet", "--version") { RedirectStandardOutput = true })!;
        await parent.WaitForExitAsync(TestContext.Current.CancellationToken);
        var lifetime = new FakeLifetime();
        using var watchdog = new ParentProcessWatchdog(parent.Id, lifetime, NullLogger<ParentProcessWatchdog>.Instance);

        await watchdog.StartAsync(TestContext.Current.CancellationToken);
        await Task.WhenAny(lifetime.Stopped, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));

        Assert.True(lifetime.Stopped.IsCompleted);
    }

    [Fact]
    public async Task Watchdog_KeepsServerRunningWhileParentIsAlive()
    {
        var lifetime = new FakeLifetime();
        using var watchdog = new ParentProcessWatchdog(Environment.ProcessId, lifetime, NullLogger<ParentProcessWatchdog>.Instance);

        await watchdog.StartAsync(TestContext.Current.CancellationToken);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        await watchdog.StopAsync(TestContext.Current.CancellationToken);

        Assert.False(lifetime.Stopped.IsCompleted);
    }

    private sealed class FakeLifetime : IHostApplicationLifetime
    {
        private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Stopped => _stopped.Task;

        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication() => _stopped.TrySetResult();
    }
}
