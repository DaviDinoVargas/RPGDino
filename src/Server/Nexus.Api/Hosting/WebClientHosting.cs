using Microsoft.Extensions.FileProviders;

namespace Nexus.Api.Hosting;

/// <summary>Entrega a interface Angular compilada pelo próprio servidor do mestre.</summary>
internal static class WebClientHosting
{
    public static WebApplication MapWebClient(this WebApplication app)
    {
        var configured = app.Configuration[ServerOptions.WebRoot];
        var root = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "wwwroot")
            : Path.GetFullPath(configured);

        if (!Directory.Exists(root) || !File.Exists(Path.Combine(root, "index.html")))
        {
            return app;
        }

        var files = new PhysicalFileProvider(root);
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
        app.MapFallbackToFile("{*path:regex(^(?!api/|hubs/|openapi/).*$)}", "index.html", new StaticFileOptions { FileProvider = files });
        return app;
    }
}
