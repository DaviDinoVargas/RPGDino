using Nexus.Api.Security;
using Nexus.Application.Administration;

namespace Nexus.Api.Endpoints;

internal static class AdministrationEndpoints
{
    public static IEndpointRouteBuilder MapAdministrationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/administracao")
            .WithTags("Administração")
            .RequireAuthorization(NexusClaims.HostPolicy);

        group.MapGet("/auditoria", async (Guid? campanha, int? limite, AdministrationService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListAuditAsync(campanha, limite ?? 100, ct)));

        group.MapGet("/identidades", async (AdministrationService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListIdentitiesAsync(ct)));

        group.MapPost("/identidades/{identityId:guid}/revogar", async (Guid identityId, HttpContext http, AdministrationService service, CancellationToken ct) =>
        {
            await service.RevokeIdentityAsync(http.User.ToActor(), identityId, ct);
            return TypedResults.NoContent();
        });

        return app;
    }
}
