using Nexus.Api.Security;
using Nexus.Application.Campaigns;
using Microsoft.AspNetCore.Mvc;
using Nexus.Application.Common;

namespace Nexus.Api.Endpoints;

internal static class CampaignEndpoints
{
    public static IEndpointRouteBuilder MapCampaignEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/campanhas")
            .WithTags("Campanhas")
            .RequireAuthorization(NexusClaims.HostPolicy);

        group.MapGet("/", async (bool? incluirArquivadas, CampaignService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListAsync(incluirArquivadas ?? false, ct)));

        group.MapGet("/{id:guid}", async (Guid id, CampaignService service, CancellationToken ct) =>
            TypedResults.Ok(await service.GetAsync(id, ct)));

        group.MapGet("/{id:guid}/painel", async (Guid id, CampaignService service, CancellationToken ct) =>
            TypedResults.Ok(await service.DashboardAsync(id, ct)));

        group.MapPost("/", async (SaveCampaignRequest request, HttpContext http, CampaignService service, CancellationToken ct) =>
        {
            var created = await service.CreateAsync(http.User.ToActor(), request, ct);
            return TypedResults.Created($"/api/campanhas/{created.Id}", created);
        });

        group.MapPut("/{id:guid}", async (Guid id, SaveCampaignRequest request, HttpContext http, CampaignService service, CancellationToken ct) =>
            TypedResults.Ok(await service.UpdateAsync(http.User.ToActor(), id, request, ct)));

        group.MapPost("/{id:guid}/arquivar", async (Guid id, HttpContext http, CampaignService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ArchiveAsync(http.User.ToActor(), id, ct)));

        group.MapPost("/{id:guid}/restaurar", async (Guid id, HttpContext http, CampaignService service, CancellationToken ct) =>
            TypedResults.Ok(await service.RestoreAsync(http.User.ToActor(), id, ct)));

        group.MapPost("/{id:guid}/duplicar", async (Guid id, DuplicateCampaignRequest request, HttpContext http, CampaignService service, CancellationToken ct) =>
        {
            var copy = await service.DuplicateAsync(http.User.ToActor(), id, request, ct);
            return TypedResults.Created($"/api/campanhas/{copy.Id}", copy);
        });

        group.MapPut("/{id:guid}/capa", async (Guid id, IFormFile arquivo, HttpContext http, CampaignService service, CancellationToken ct) =>
            {
                if (arquivo.Length > ImageSignature.MaxCoverBytes)
                {
                    return Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: "A capa deve ter até 5 MB.");
                }

                using var buffer = new MemoryStream();
                await arquivo.CopyToAsync(buffer, ct);
                return Results.Ok(await service.SetCoverAsync(http.User.ToActor(), id, buffer.ToArray(), ct));
            })
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(ImageSignature.MaxCoverBytes + 64 * 1024));

        group.MapGet("/{id:guid}/capa", async (Guid id, CampaignService service, CancellationToken ct) =>
            await service.OpenCoverAsync(id, ct) is { } cover
                ? Results.Stream(cover.Content, cover.ContentType)
                : Results.NotFound());

        return app;
    }
}
