using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Nexus.IntegrationTests.Api;

public sealed class CampaignTests
{
    private static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Host_CreatesEditsAndListsCampaigns()
    {
        await using var factory = new NexusApiFactory();
        using var host = await factory.CreateHostClientAsync();

        var created = await CreateAsync(host, "Ecos do Abismo");
        using var update = await host.PutAsJsonAsync($"/api/campanhas/{created.Id}", new
        {
            name = "Ecos do Abismo",
            description = "Fantasia sombria",
            gameSystem = "Sistema próprio",
            setting = "Costa das Cinzas",
            story = "Um farol se apaga.",
            expectedVersion = created.Version,
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var list = await host.GetFromJsonAsync<List<Campaign>>("/api/campanhas");
        var item = Assert.Single(list!);
        Assert.Equal("Costa das Cinzas", item.Setting);
    }

    [Fact]
    public async Task Update_WithStaleVersion_Returns409()
    {
        await using var factory = new NexusApiFactory();
        using var host = await factory.CreateHostClientAsync();
        var created = await CreateAsync(host, "Versões");
        using var first = await host.PutAsJsonAsync($"/api/campanhas/{created.Id}", new { name = "V2", expectedVersion = created.Version });
        first.EnsureSuccessStatusCode();

        using var stale = await host.PutAsJsonAsync($"/api/campanhas/{created.Id}", new { name = "V3", expectedVersion = created.Version });

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Contains("conflito_de_versao", await stale.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Player_CannotManageCampaigns()
    {
        await using var factory = new NexusApiFactory();
        var (player, _) = await factory.CreatePlayerClientAsync("Lia");

        using var list = await player.GetAsync("/api/campanhas");
        using var create = await player.PostAsJsonAsync("/api/campanhas", new { name = "Invasão" });

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        player.Dispose();
    }

    [Fact]
    public async Task ArchivedCampaigns_AreHiddenByDefault_AndCanBeRestored()
    {
        await using var factory = new NexusApiFactory();
        using var host = await factory.CreateHostClientAsync();
        var created = await CreateAsync(host, "Antiga");

        (await host.PostAsync($"/api/campanhas/{created.Id}/arquivar", null)).Dispose();
        Assert.Empty((await host.GetFromJsonAsync<List<Campaign>>("/api/campanhas"))!);
        Assert.Single((await host.GetFromJsonAsync<List<Campaign>>("/api/campanhas?incluirArquivadas=true"))!);

        (await host.PostAsync($"/api/campanhas/{created.Id}/restaurar", null)).Dispose();
        Assert.Single((await host.GetFromJsonAsync<List<Campaign>>("/api/campanhas"))!);
    }

    [Fact]
    public async Task Cover_AcceptsImagesBySignature_AndDuplicateCopiesIt()
    {
        await using var factory = new NexusApiFactory();
        using var host = await factory.CreateHostClientAsync();
        var created = await CreateAsync(host, "Com capa");

        using (var fake = Upload("capa.png", "não sou imagem"u8.ToArray()))
        {
            using var rejected = await host.PutAsync($"/api/campanhas/{created.Id}/capa", fake);
            Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        }

        using (var png = Upload("qualquer.bin", TinyPng))
        {
            using var accepted = await host.PutAsync($"/api/campanhas/{created.Id}/capa", png);
            Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        }

        using var cover = await host.GetAsync($"/api/campanhas/{created.Id}/capa");
        Assert.Equal("image/png", cover.Content.Headers.ContentType?.MediaType);

        using var duplicate = await host.PostAsJsonAsync($"/api/campanhas/{created.Id}/duplicar", new { name = (string?)null });
        var copy = await duplicate.Content.ReadFromJsonAsync<Campaign>();
        Assert.Equal("Com capa (cópia)", copy?.Name);
        using var copyCover = await host.GetAsync($"/api/campanhas/{copy!.Id}/capa");
        Assert.Equal(HttpStatusCode.OK, copyCover.StatusCode);
    }

    [Fact]
    public async Task Dashboard_ShowsRecentActivity()
    {
        await using var factory = new NexusApiFactory();
        using var host = await factory.CreateHostClientAsync();
        var created = await CreateAsync(host, "Painel");

        var dashboard = await host.GetFromJsonAsync<Dashboard>($"/api/campanhas/{created.Id}/painel");

        Assert.Equal("Painel", dashboard?.Campaign.Name);
        Assert.Contains(dashboard!.RecentActivity, a => a.Action == "campanha.criar");
    }

    [Fact]
    public async Task Campaigns_SurviveServerRestart()
    {
        using var directory = new TempDataDirectory();
        Guid id;
        await using (var first = new NexusApiFactory(directory))
        {
            using var host = await first.CreateHostClientAsync();
            id = (await CreateAsync(host, "Persistente")).Id;
        }

        await using var second = new NexusApiFactory(directory);
        using var again = await second.CreateHostClientAsync();
        var campaign = await again.GetFromJsonAsync<Campaign>($"/api/campanhas/{id}");
        Assert.Equal("Persistente", campaign?.Name);
    }

    internal static async Task<Campaign> CreateAsync(HttpClient host, string name)
    {
        using var response = await host.PostAsJsonAsync("/api/campanhas", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Campaign>())!;
    }

    private static MultipartFormDataContent Upload(string fileName, byte[] bytes)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent { { content, "arquivo", fileName } };
    }

    internal sealed record Campaign(Guid Id, string Name, string Setting, string Status, long Version);

    private sealed record Activity(string Action);

    private sealed record Dashboard(Campaign Campaign, List<Activity> RecentActivity);
}
