using System.Diagnostics;

namespace Nexus.Api.Hosting;

/// <summary>
/// Encerra o servidor de forma ordenada quando o aplicativo desktop que o iniciou termina
/// (inclusive por falha), para não deixar a porta ocupada nem o banco aberto.
/// </summary>
internal sealed partial class ParentProcessWatchdog(
    int parentPid,
    IHostApplicationLifetime lifetime,
    ILogger<ParentProcessWatchdog> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Process parent;
        try
        {
            parent = Process.GetProcessById(parentPid);
        }
        catch (ArgumentException)
        {
            LogParentGone(logger, parentPid);
            lifetime.StopApplication();
            return;
        }

        using (parent)
        {
            try
            {
                await parent.WaitForExitAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        LogParentGone(logger, parentPid);
        lifetime.StopApplication();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Processo pai {Pid} encerrado; desligando o servidor.")]
    private static partial void LogParentGone(ILogger logger, int pid);
}
