using FluentValidation;
using Nexus.Domain.Authorization;
using Nexus.Domain.Rooms;

namespace Nexus.Application.Rooms;

/// <summary>Opções de comando: identificador de operação (idempotência) e versão esperada.</summary>
public sealed record CommandOptions(Guid? OperationId = null, long? ExpectedVersion = null)
{
    public static readonly CommandOptions None = new();
}

public sealed record CreateRoomRequest(
    string Name,
    int MaxPlayers = 6,
    RoomVisibility Visibility = RoomVisibility.Private,
    bool AllowSpectators = true,
    bool RequireApproval = true,
    string? Password = null);

public sealed record UpdateRoomRequest(
    string Name,
    int MaxPlayers,
    RoomVisibility Visibility,
    bool AllowSpectators,
    bool RequireApproval,
    long? ExpectedVersion = null);

public sealed record SetRoomPasswordRequest(string? Password);

public sealed record JoinRoomRequest(string Code, string? Password = null, bool AsSpectator = false, string? DisplayName = null);

public sealed record ChangeRoleRequest(ParticipantRole Role);

public sealed record SetPermissionRequest(string Permission, bool? Allowed);

public sealed record ParticipantAdminView(
    Guid Id,
    Guid IdentityId,
    string DisplayName,
    ParticipantRole Role,
    ParticipantStatus Status,
    DateTimeOffset RequestedAt,
    DateTimeOffset? DecidedAt,
    bool Online,
    IReadOnlyList<string> EffectivePermissions,
    IReadOnlyDictionary<string, bool> PermissionOverrides);

public sealed record RoomAdminView(
    Guid Id,
    Guid CampaignId,
    string Name,
    string AccessCode,
    DateTimeOffset AccessCodeGeneratedAt,
    bool HasPassword,
    int MaxPlayers,
    RoomVisibility Visibility,
    bool AllowSpectators,
    bool RequireApproval,
    RoomStatus Status,
    long Version,
    IReadOnlyList<ParticipantAdminView> Participants);

/// <summary>Informação mínima exibida antes de entrar, a partir do código.</summary>
public sealed record RoomLookup(string Name, string CampaignName, RoomStatus Status, bool RequiresPassword, bool AllowSpectators);

public sealed record PublicRoom(string Name, string CampaignName, string AccessCode, bool RequiresPassword, int Players, int MaxPlayers);

public sealed record JoinResult(Guid RoomId, Guid ParticipantId, ParticipantStatus Status, ParticipantRole Role);

public sealed record RoomSession(Guid RoomId, Guid ParticipantId, ParticipantRole Role, IReadOnlyList<string> Permissions, string AccessToken, DateTimeOffset ExpiresAt);

public sealed record MemberView(Guid ParticipantId, string DisplayName, ParticipantRole Role, bool Online);

public sealed record SelfView(Guid ParticipantId, string DisplayName, ParticipantRole Role, ParticipantStatus Status, IReadOnlyList<string> Permissions);

/// <summary>Estado da sala projetado para um destinatário específico.</summary>
public sealed record RoomState(
    Guid RoomId,
    string RoomName,
    string CampaignName,
    RoomStatus Status,
    long Version,
    SelfView Me,
    IReadOnlyList<MemberView> Members);

public sealed record InviteLink(string Kind, string Label, string Url, string QrSvg);

public sealed record RoomInvite(string AccessCode, string AccessCodeDisplay, bool ListeningOnLan, IReadOnlyList<InviteLink> Links);

public sealed class CreateRoomValidator : AbstractValidator<CreateRoomRequest>
{
    public CreateRoomValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Room.NameMaxLength);
        RuleFor(r => r.MaxPlayers).InclusiveBetween(1, Room.MaxPlayersLimit);
        RuleFor(r => r.Password).MaximumLength(128);
    }
}

public sealed class UpdateRoomValidator : AbstractValidator<UpdateRoomRequest>
{
    public UpdateRoomValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Room.NameMaxLength);
        RuleFor(r => r.MaxPlayers).InclusiveBetween(1, Room.MaxPlayersLimit);
    }
}

public sealed class JoinRoomValidator : AbstractValidator<JoinRoomRequest>
{
    public JoinRoomValidator()
    {
        RuleFor(r => r.Code).NotEmpty().MaximumLength(16);
        RuleFor(r => r.Password).MaximumLength(128);
        RuleFor(r => r.DisplayName).MaximumLength(40);
    }
}

public sealed class SetPermissionValidator : AbstractValidator<SetPermissionRequest>
{
    public SetPermissionValidator() =>
        RuleFor(r => r.Permission).Must(p => PermissionCatalog.Assignable.Contains(p))
            .WithMessage("Permissão desconhecida ou não atribuível.");
}
