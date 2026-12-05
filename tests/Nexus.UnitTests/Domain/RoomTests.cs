using Nexus.Domain;
using Nexus.Domain.Authorization;
using Nexus.Domain.Rooms;
using Nexus.SharedKernel;

namespace Nexus.UnitTests.Domain;

public sealed class RoomTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly IdentityId Host = IdentityId.New();

    private static Room NewRoom(int maxPlayers = 4, bool requireApproval = true, bool allowSpectators = true) =>
        Room.Create(
            CampaignId.New(),
            new RoomSettings("Mesa principal", maxPlayers, RoomVisibility.Private, allowSpectators, requireApproval),
            Host,
            "Mestre",
            Now);

    [Fact]
    public void Create_AddsHostAsApprovedGameMaster()
    {
        var room = NewRoom();

        var master = Assert.Single(room.Participants);
        Assert.Equal(ParticipantRole.GameMaster, master.Role);
        Assert.True(master.HasAccess);
        Assert.True(master.Can(PermissionCatalog.RoomManage));
    }

    [Fact]
    public void RequestJoin_WithApproval_StaysPendingUntilMasterDecides()
    {
        var room = NewRoom();
        var player = room.RequestJoin(IdentityId.New(), "Lia", asSpectator: false, Now);

        Assert.Equal(ParticipantStatus.Pending, player.Status);
        Assert.Empty(player.EffectivePermissions());

        room.Approve(player.Id, Now);
        Assert.True(player.Can(PermissionCatalog.ChatSend));
        Assert.False(player.Can(PermissionCatalog.RoomManage));
    }

    [Fact]
    public void RequestJoin_WithoutApproval_IsApprovedImmediately()
    {
        var room = NewRoom(requireApproval: false);
        var player = room.RequestJoin(IdentityId.New(), "Ivo", asSpectator: false, Now);

        Assert.Equal(ParticipantStatus.Approved, player.Status);
    }

    [Fact]
    public void ApprovedIdentity_ReconnectsWithoutNewApproval()
    {
        var room = NewRoom();
        var identity = IdentityId.New();
        var first = room.RequestJoin(identity, "Lia", false, Now);
        room.Approve(first.Id, Now);

        var again = room.RequestJoin(identity, "Lia R.", false, Now);

        Assert.Same(first, again);
        Assert.Equal(ParticipantStatus.Approved, again.Status);
        Assert.Equal("Lia R.", again.DisplayName);
    }

    [Fact]
    public void Approve_RespectsPlayerLimit_ButNotForSpectators()
    {
        var room = NewRoom(maxPlayers: 1);
        var p1 = room.RequestJoin(IdentityId.New(), "A", false, Now);
        var p2 = room.RequestJoin(IdentityId.New(), "B", false, Now);
        var spectator = room.RequestJoin(IdentityId.New(), "C", true, Now);

        room.Approve(p1.Id, Now);
        var ex = Assert.Throws<DomainRuleException>(() => room.Approve(p2.Id, Now));
        Assert.Equal("sala_cheia", ex.Code);

        room.Approve(spectator.Id, Now);
        Assert.Equal(ParticipantStatus.Approved, spectator.Status);
    }

    [Fact]
    public void BlockedIdentity_CannotRequestAgain_UntilUnblocked()
    {
        var room = NewRoom();
        var identity = IdentityId.New();
        var p = room.RequestJoin(identity, "Rex", false, Now);
        room.Approve(p.Id, Now);

        room.Block(p.Id, Now);
        Assert.Throws<DomainRuleException>(() => room.RequestJoin(identity, "Rex", false, Now));

        room.Unblock(p.Id, Now);
        var again = room.RequestJoin(identity, "Rex", false, Now);
        Assert.Equal(ParticipantStatus.Pending, again.Status);
    }

    [Fact]
    public void Kick_RevokesAccessAndInvalidatesTokens()
    {
        var room = NewRoom();
        var p = room.RequestJoin(IdentityId.New(), "Rex", false, Now);
        room.Approve(p.Id, Now);
        var generation = p.AccessGeneration;

        room.Kick(p.Id, Now);

        Assert.False(p.HasAccess);
        Assert.Equal(generation + 1, p.AccessGeneration);
    }

    [Fact]
    public void MasterCannotBeKicked()
    {
        var room = NewRoom();
        var master = room.Participants.Single();

        Assert.Throws<DomainRuleException>(() => room.Kick(master.Id, Now));
    }

    [Fact]
    public void PausedRoom_RejectsNewcomers_ButAcceptsApprovedReconnection()
    {
        var room = NewRoom();
        var identity = IdentityId.New();
        var p = room.RequestJoin(identity, "Lia", false, Now);
        room.Approve(p.Id, Now);
        room.Pause(Now);

        Assert.Throws<DomainRuleException>(() => room.RequestJoin(IdentityId.New(), "Novo", false, Now));
        Assert.Same(p, room.RequestJoin(identity, "Lia", false, Now));
    }

    [Fact]
    public void SpectatorsCanBeDisabled()
    {
        var room = NewRoom(allowSpectators: false);
        var ex = Assert.Throws<DomainRuleException>(() => room.RequestJoin(IdentityId.New(), "Espectador", true, Now));
        Assert.Equal("espectadores_desativados", ex.Code);
    }

    [Fact]
    public void RegenerateCode_ReplacesCodeAndRaisesEvent()
    {
        var room = NewRoom();
        var previous = room.AccessCode;

        var next = room.RegenerateCode(Now);

        Assert.NotEqual(previous, next);
        Assert.Contains(room.DomainEvents, e => e is RoomCodeRegenerated r && r.PreviousCode == previous.Value);
    }

    [Fact]
    public void IndividualDenial_OverridesRolePermission()
    {
        var room = NewRoom();
        var p = room.RequestJoin(IdentityId.New(), "Lia", false, Now);
        room.Approve(p.Id, Now);

        room.SetPermission(p.Id, PermissionCatalog.ChatSend, allowed: false, Now);
        Assert.False(p.Can(PermissionCatalog.ChatSend));

        room.SetPermission(p.Id, PermissionCatalog.ChatSend, allowed: null, Now);
        Assert.True(p.Can(PermissionCatalog.ChatSend));
    }

    [Fact]
    public void IndividualGrant_ExtendsSpectatorPermissions()
    {
        var room = NewRoom();
        var s = room.RequestJoin(IdentityId.New(), "Espectador", true, Now);
        room.Approve(s.Id, Now);
        Assert.False(s.Can(PermissionCatalog.ChatSend));

        room.SetPermission(s.Id, PermissionCatalog.ChatSend, allowed: true, Now);
        Assert.True(s.Can(PermissionCatalog.ChatSend));
    }

    [Fact]
    public void SetPermission_RejectsAdministrativePermissions()
    {
        var room = NewRoom();
        var p = room.RequestJoin(IdentityId.New(), "Lia", false, Now);

        Assert.Throws<DomainRuleException>(() => room.SetPermission(p.Id, PermissionCatalog.RoomManage, true, Now));
    }

    [Fact]
    public void ReducingLimitBelowApprovedPlayers_IsRejected()
    {
        var room = NewRoom(maxPlayers: 3);
        foreach (var name in new[] { "A", "B" })
        {
            room.Approve(room.RequestJoin(IdentityId.New(), name, false, Now).Id, Now);
        }

        Assert.Throws<DomainRuleException>(() =>
            room.UpdateSettings(new RoomSettings("Mesa", 1, RoomVisibility.Private, true, true)));
    }
}
