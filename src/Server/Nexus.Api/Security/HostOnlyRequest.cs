using System.Net;

namespace Nexus.Api.Security;

/// <summary>
/// Decide se a requisição veio do próprio computador do mestre. Exige endereço de loopback,
/// cabeçalho Host local e ausência de cabeçalhos de proxy, para que um túnel instalado
/// no PC do mestre não transforme visitantes remotos em mestre.
/// </summary>
public static class HostOnlyRequest
{
    private static readonly string[] ProxyHeaders = ["X-Forwarded-For", "X-Forwarded-Host", "Forwarded", "X-Real-IP", "CF-Connecting-IP"];

    public static bool IsFromHostMachine(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote is null || !IPAddress.IsLoopback(remote))
        {
            return false;
        }

        if (ProxyHeaders.Any(h => context.Request.Headers.ContainsKey(h)))
        {
            return false;
        }

        var host = context.Request.Host.Host;
        return host is "localhost" or "127.0.0.1" or "[::1]" or "::1";
    }
}
