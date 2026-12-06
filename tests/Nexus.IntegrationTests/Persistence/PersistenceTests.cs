using Microsoft.Extensions.DependencyInjection;
using Nexus.Application.Abstractions;
using Nexus.Domain;
using Nexus.Domain.Authorization;
using Nexus.Domain.Campaigns;
using Nexus.Domain.Rooms;
using Nexus.Infrastructure.Storage;
using Nexus.SharedKernel;

namespace Nexus.IntegrationTests.Persistence;

public sealed class PersistenceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 21, 0, 0, TimeSpan.FromHours(-3));

    private static async Task<(CampaignId Campaign, RoomId Room, ParticipantId Player)> SeedAsync(PersistenceFixture fixture)
    {
        await using var scope = fixture.Scope();
        var sp = scope.ServiceProvider;
        var campaign = Campaign.Create(new CampaignDetails("Ecos do Abismo", GameSystem: "Sistema próprio"), Now);
        var room = Room.Create(campaign.Id, new RoomSettings("Mesa", 4, RoomVisibility.Private, true, true), IdentityId.New(), "Mestre", Now);
        var player = room.RequestJoin(IdentityId.New(), "Lia", false, Now);
        room.Approve(player.Id, Now);
        room.SetPermission(player.Id, PermissionCatalog.DiceRoll, false, Now);

        sp.GetRequiredService<ICampaignRepository>().Add(campaign);
        sp.GetRequiredService<IRoomRepository>().Add(room);
        await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        return (campaign.Id, room.Id, player.Id);
    }

    [Fact]
    public async Task Room_RoundTripsCodeParticipantsAndOverrides()
    {
        await using var fixture = await PersistenceFixture.CreateAsync();
        var (campaignId, roomId, playerId) = await SeedAsync(fixture);

        await using var scope = fixture.Scope();
        var rooms = scope.ServiceProvider.GetRequiredService<IRoomRepository>();
        var room = await rooms.FindAsync(roomId);

        Assert.NotNull(room);
        Assert.Equal(campaignId, room.CampaignId);
        Assert.Equal(2, room.Participants.Count);
        var player = room.Find(playerId);
        Assert.Equal(ParticipantStatus.Approved, player.Status);
        Assert.False(player.Can(PermissionCatalog.DiceRoll));
        Assert.True(player.Can(PermissionCatalog.ChatSend));

        var byCode = await rooms.FindByCodeAsync(room.AccessCode);
        Assert.Equal(roomId, byCode?.Id);
    }

    [Fact]
    public async Task ConcurrentEdits_SecondWriterGetsVersionConflict()
    {
        await using var fixture = await PersistenceFixture.CreateAsync();
        var (_, roomId, _) = await SeedAsync(fixture);

        await using var first = fixture.Scope();
        await using var second = fixture.Scope();
        var roomA = await first.ServiceProvider.GetRequiredService<IRoomRepository>().FindAsync(roomId);
        var roomB = await second.ServiceProvider.GetRequiredService<IRoomRepository>().FindAsync(roomId);

        roomA!.Pause(Now);
        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();

        roomB!.Close(Now);
        var ex = await Assert.ThrowsAsync<DomainRuleException>(() =>
            second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());
        Assert.Equal("conflito_de_versao", ex.Code);
    }

    [Fact]
    public async Task OperationLog_ReturnsRecordedResultForSameActorOnly()
    {
        await using var fixture = await PersistenceFixture.CreateAsync();
        var actor = IdentityId.New();
        var operation = Guid.NewGuid();

        await using (var scope = fixture.Scope())
        {
            scope.ServiceProvider.GetRequiredService<IOperationLog>().Record(operation, actor, "teste", new Sample("ok", 3));
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        await using (var scope = fixture.Scope())
        {
            var log = scope.ServiceProvider.GetRequiredService<IOperationLog>();
            Assert.Equal(new Sample("ok", 3), await log.FindResultAsync<Sample>(operation, actor));
            Assert.Null(await log.FindResultAsync<Sample>(operation, IdentityId.New()));
        }
    }

    [Fact]
    public async Task DomainEvents_AreDispatchedAfterCommit()
    {
        var subscriber = new RecordingSubscriber();
        await using var fixture = await PersistenceFixture.CreateAsync(s =>
            s.AddSingleton<IDomainEventSubscriber<CampaignCreated>>(subscriber));

        await using var scope = fixture.Scope();
        var campaign = Campaign.Create(new CampaignDetails("Eventos"), Now);
        scope.ServiceProvider.GetRequiredService<ICampaignRepository>().Add(campaign);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();

        Assert.Equal(campaign.Id, Assert.Single(subscriber.Received).CampaignId);
        Assert.Empty(campaign.DomainEvents);
    }

    [Fact]
    public async Task Campaign_DateTimeOffsetPreservesOrderAndOffset()
    {
        await using var fixture = await PersistenceFixture.CreateAsync();
        await using (var scope = fixture.Scope())
        {
            var repo = scope.ServiceProvider.GetRequiredService<ICampaignRepository>();
            repo.Add(Campaign.Create(new CampaignDetails("Antiga"), Now));
            repo.Add(Campaign.Create(new CampaignDetails("Recente"), Now.AddHours(1)));
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        await using (var scope = fixture.Scope())
        {
            var list = await scope.ServiceProvider.GetRequiredService<ICampaignRepository>().ListAsync(includeArchived: false);
            Assert.Equal(["Recente", "Antiga"], list.Select(c => c.Name));
            Assert.Equal(Now.Offset, list[1].CreatedAt.Offset);
        }
    }

    [Theory]
    [InlineData("../fora.txt")]
    [InlineData("..\\..\\windows\\system32")]
    [InlineData("sub/../../fora")]
    [InlineData("sub\\..\\..\\fora")]
    [InlineData("/etc/passwd")]
    public void SafeCombine_RejectsPathTraversal(string relative)
    {
        using var dir = new TempDataDirectory();
        Assert.Throws<UnauthorizedAccessException>(() => NexusPaths.SafeCombine(dir.Path, relative));
    }

    [Fact]
    public void Paths_CreatesExpectedFolderStructure()
    {
        using var dir = new TempDataDirectory();
        var paths = new NexusPaths(dir.Path);
        paths.EnsureCreated();

        foreach (var folder in new[] { "Campaigns", "Maps", "Characters", "Creatures", "Systems", "Assets", "Sessions", "Backups", "Logs", "Settings" })
        {
            Assert.True(Directory.Exists(Path.Combine(dir.Path, folder)), folder);
        }
    }

    private sealed record Sample(string Value, int Count);

    private sealed class RecordingSubscriber : IDomainEventSubscriber<CampaignCreated>
    {
        public List<CampaignCreated> Received { get; } = [];

        public Task HandleAsync(CampaignCreated domainEvent, CancellationToken cancellationToken)
        {
            Received.Add(domainEvent);
            return Task.CompletedTask;
        }
    }
}
