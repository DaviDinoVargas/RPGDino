using Nexus.Application.Abstractions;

namespace Nexus.Api.Hosting;

/// <summary>
/// Opções de linha de comando do servidor. O aplicativo desktop as utiliza para
/// apontar a pasta de dados, a interface compilada e o processo pai.
/// </summary>
public static class ServerOptions
{
    public const string DataDirectory = "Nexus:DataDirectory";
    public const string WebRoot = "Nexus:WebRoot";
    public const string Port = "Nexus:Port";
    public const string ParentPid = "Nexus:ParentPid";
    public const string ExposeApiDocs = "Nexus:ExposeApiDocs";

    public static readonly Dictionary<string, string> SwitchMappings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["--data-dir"] = DataDirectory,
        ["--web-root"] = WebRoot,
        ["--port"] = Port,
        ["--parent-pid"] = ParentPid,
    };

    /// <summary>Monta a URL de escuta a partir das configurações do anfitrião.</summary>
    public static string ListenUrl(HostSettings settings, int? portOverride) =>
        $"http://{(settings.ListenOnLan ? "0.0.0.0" : "127.0.0.1")}:{portOverride ?? settings.Port}";
}
