using Nexus.Api.Security;
using Nexus.Application.Rooms;

namespace Nexus.Api.Endpoints;

internal static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        MapMasterEndpoints(app);
        MapPlayerEndpoints(app);
        return app;
    }

    private static void MapMasterEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/campanhas/{campaignId:guid}/salas", async (Guid campaignId, RoomService service, CancellationToken ct) =>
                TypedResults.Ok(await service.ListByCampaignAsync(campaignId, ct)))
            .WithTags("Salas (mestre)")
            .RequireAuthorization(NexusClaims.HostPolicy);

        app.MapPost("/api/campanhas/{campaignId:guid}/salas", async (Guid campaignId, CreateRoomRequest request, HttpContext http, RoomService service, CancellationToken ct) =>
            {
                var room = await service.CreateAsync(http.User.ToActor(), campaignId, request, ct);
                return TypedResults.Created($"/api/salas/{room.Id}", room);
            })
            .WithTags("Salas (mestre)")
            .RequireAuthorization(NexusClaims.HostPolicy);

        var room = app.MapGroup("/api/salas/{roomId:guid}")
            .WithTags("Salas (mestre)")
            .RequireAuthorization(NexusClaims.HostPolicy);

        room.MapGet("/", async (Guid roomId, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.GetAdminAsync(roomId, ct)));

        room.MapPut("/", async (Guid roomId, UpdateRoomRequest request, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.UpdateSettingsAsync(http.User.ToActor(), roomId, request, ct)));

        room.MapPut("/senha", async (Guid roomId, SetRoomPasswordRequest request, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.SetPasswordAsync(http.User.ToActor(), roomId, request, ct)));

        room.MapGet("/convite", async (Guid roomId, InviteService service, CancellationToken ct) =>
            TypedResults.Ok(await service.GetInviteAsync(roomId, ct)));

        room.MapPost("/codigo", async (Guid roomId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.RegenerateCodeAsync(http.User.ToActor(), roomId, http.Request.ToCommandOptions(), ct)));

        room.MapPost("/pausar", async (Guid roomId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.PauseAsync(http.User.ToActor(), roomId, http.Request.ToCommandOptions(), ct)));

        room.MapPost("/retomar", async (Guid roomId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ResumeAsync(http.User.ToActor(), roomId, http.Request.ToCommandOptions(), ct)));

        room.MapPost("/encerrar", async (Guid roomId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.CloseAsync(http.User.ToActor(), roomId, http.Request.ToCommandOptions(), ct)));

        var participant = room.MapGroup("/participantes/{participantId:guid}");

        participant.MapPost("/aprovar", async (Guid roomId, Guid participantId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ApproveAsync(http.User.ToActor(), roomId, participantId, http.Request.ToCommandOptions(), ct)));

        participant.MapPost("/rejeitar", async (Guid roomId, Guid participantId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.RejectAsync(http.User.ToActor(), roomId, participantId, http.Request.ToCommandOptions(), ct)));

        participant.MapPost("/expulsar", async (Guid roomId, Guid participantId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.KickAsync(http.User.ToActor(), roomId, participantId, http.Request.ToCommandOptions(), ct)));

        participant.MapPost("/bloquear", async (Guid roomId, Guid participantId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.BlockAsync(http.User.ToActor(), roomId, participantId, http.Request.ToCommandOptions(), ct)));

        participant.MapPost("/desbloquear", async (Guid roomId, Guid participantId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.UnblockAsync(http.User.ToActor(), roomId, participantId, http.Request.ToCommandOptions(), ct)));

        participant.MapPut("/papel", async (Guid roomId, Guid participantId, ChangeRoleRequest request, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ChangeRoleAsync(http.User.ToActor(), roomId, participantId, request, ct)));

        participant.MapPut("/permissoes", async (Guid roomId, Guid participantId, SetPermissionRequest request, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.SetPermissionAsync(http.User.ToActor(), roomId, participantId, request, ct)));
    }

    private static void MapPlayerEndpoints(IEndpointRouteBuilder app)
    {
        var entry = app.MapGroup("/api/entrada")
            .WithTags("Entrada de jogadores")
            .RequireRateLimiting(AuthenticationSetup.JoinRateLimit);

        entry.MapGet("/salas-publicas", async (RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListPublicAsync(ct)));

        entry.MapGet("/{code}", async (string code, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.LookupAsync(code, ct)));

        entry.MapPost("/", async (JoinRoomRequest request, HttpContext http, RoomService service, CancellationToken ct) =>
                TypedResults.Ok(await service.JoinAsync(http.User.ToActor(), request, ct)))
            .RequireAuthorization();

        var session = app.MapGroup("/api/salas/{roomId:guid}")
            .WithTags("Sessão na sala")
            .RequireAuthorization();

        session.MapPost("/sessao", async (Guid roomId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.OpenSessionAsync(http.User.ToActor(), roomId, ct)));

        session.MapGet("/estado", async (Guid roomId, HttpContext http, RoomService service, CancellationToken ct) =>
            TypedResults.Ok(await service.GetStateAsync(http.User.ToActor(), roomId, ct)));
    }
}
