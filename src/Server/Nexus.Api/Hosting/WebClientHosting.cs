using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;

namespace Nexus.Api.Hosting;

/// <summary>Entrega a interface Angular compilada pelo próprio servidor do mestre.</summary>
internal static class WebClientHosting
{
    private const string IndexFile = "index.html";

    /// <summary>
    /// Arquivos estáticos precisam vir antes do roteamento; caso contrário, o fallback do SPA
    /// é escolhido como endpoint e o middleware de arquivos deixa a requisição passar.
    /// </summary>
    public static PhysicalFileProvider? UseWebClientFiles(this WebApplication app)
    {
        var configured = app.Configuration[ServerOptions.WebRoot];
        var root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "wwwroot")
            : Path.GetFullPath(configured);

        if (!File.Exists(Path.Combine(root, IndexFile)))
        {
            return null;
        }

        var files = new PhysicalFileProvider(root);
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        app.UseStaticFiles(StaticOptions(files));
        return files;
    }

    /// <summary>Rotas do cliente (ex.: /mestre, /entrar/ABCD-2345) devolvem o index.html.</summary>
    public static WebApplication MapWebClientFallback(this WebApplication app, PhysicalFileProvider? files)
    {
        if (files is not null)
        {
            app.MapFallbackToFile("{*path:regex(^(?!api/|hubs/|openapi/).*$)}", IndexFile, StaticOptions(files));
        }

        return app;
    }

    private static StaticFileOptions StaticOptions(IFileProvider files) => new()
    {
        FileProvider = files,
        OnPrepareResponse = context =>
        {
            // Os pacotes têm hash no nome; o index.html sempre é revalidado para pegar a versão nova.
            context.Context.Response.Headers[HeaderNames.CacheControl] =
                string.Equals(context.File.Name, IndexFile, StringComparison.OrdinalIgnoreCase)
                    ? "no-cache"
                    : "public, max-age=31536000, immutable";
        },
    };
}
