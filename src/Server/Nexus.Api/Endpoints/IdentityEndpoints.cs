using Nexus.Api.Security;
using Nexus.Application.Identity;

namespace Nexus.Api.Endpoints;

internal static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identidades").WithTags("Identidades");

        group.MapPost("/", async (RegisterIdentityRequest request, IdentityService service, CancellationToken ct) =>
                TypedResults.Created("/api/identidades/eu", await service.RegisterAsync(request, ct)))
            .RequireRateLimiting(AuthenticationSetup.IdentityRateLimit)
            .WithSummary("Cria uma identidade persistente de jogador. O segredo é exibido uma única vez.");

        group.MapPost("/token", async (AuthenticateIdentityRequest request, IdentityService service, CancellationToken ct) =>
                TypedResults.Ok(await service.AuthenticateAsync(request, ct)))
            .RequireRateLimiting(AuthenticationSetup.IdentityRateLimit)
            .WithSummary("Troca identificador e segredo por um token de acesso com expiração.");

        group.MapGet("/eu", async (HttpContext http, IdentityService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetProfileAsync(http.User.ToActor(), ct)))
            .RequireAuthorization();

        group.MapPut("/eu", async (RenameIdentityRequest request, HttpContext http, IdentityService service, CancellationToken ct) =>
                TypedResults.Ok(await service.RenameAsync(http.User.ToActor(), request, ct)))
            .RequireAuthorization();

        app.MapPost("/api/anfitriao/sessao", async (HttpContext http, IdentityService service, CancellationToken ct) =>
                HostOnlyRequest.IsFromHostMachine(http)
                    ? Results.Ok(await service.OpenHostSessionAsync(ct))
                    : Results.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "A sessão do mestre só pode ser aberta no computador anfitrião.",
                        extensions: new Dictionary<string, object?> { ["code"] = "somente_anfitriao" }))
            .WithTags("Anfitrião")
            .WithSummary("Abre a sessão do mestre a partir do próprio computador anfitrião.");

        return app;
    }
}
