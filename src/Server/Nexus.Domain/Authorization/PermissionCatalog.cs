namespace Nexus.Domain.Authorization;

/// <summary>Papel de um participante dentro de uma sala.</summary>
public enum ParticipantRole
{
    GameMaster = 0,
    Player = 1,
    Spectator = 2,
}

/// <summary>Catálogo de permissões verificadas pelo servidor.</summary>
public static class PermissionCatalog
{
    public const string CampaignManage = "campanha.gerenciar";
    public const string RoomManage = "sala.gerenciar";
    public const string RoomView = "sala.visualizar";
    public const string ParticipantsView = "sala.participantes.ver";
    public const string ChatSend = "chat.enviar";
    public const string DiceRoll = "dados.rolar";
    public const string MapView = "mapa.visualizar";
    public const string TokenMoveOwn = "token.mover.proprio";

    /// <summary>Permissões que podem ser concedidas ou negadas individualmente pelo mestre.</summary>
    public static readonly IReadOnlyList<string> Assignable =
    [
        RoomView,
        ParticipantsView,
        ChatSend,
        DiceRoll,
        MapView,
        TokenMoveOwn,
    ];

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [CampaignManage, RoomManage, .. Assignable],
        StringComparer.Ordinal);

    public static bool IsKnown(string permission) => All.Contains(permission);
}

/// <summary>Permissões padrão por papel. Exceções individuais ficam no participante.</summary>
public static class RolePermissions
{
    private static readonly Dictionary<ParticipantRole, HashSet<string>> Defaults = new()
    {
        [ParticipantRole.GameMaster] = [.. PermissionCatalog.All],
        [ParticipantRole.Player] =
        [
            PermissionCatalog.RoomView,
            PermissionCatalog.ParticipantsView,
            PermissionCatalog.ChatSend,
            PermissionCatalog.DiceRoll,
            PermissionCatalog.MapView,
            PermissionCatalog.TokenMoveOwn,
        ],
        [ParticipantRole.Spectator] =
        [
            PermissionCatalog.RoomView,
            PermissionCatalog.ParticipantsView,
            PermissionCatalog.MapView,
        ],
    };

    public static IReadOnlySet<string> For(ParticipantRole role) => Defaults[role];
}
