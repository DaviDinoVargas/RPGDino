using System.Net;

namespace Nexus.IntegrationTests.Api;

public sealed class WebClientTests : IDisposable
{
    private readonly TempDataDirectory _webRoot = new();

    public WebClientTests()
    {
        File.WriteAllText(Path.Combine(_webRoot.Path, "index.html"), "<!doctype html><nx-root></nx-root>");
        File.WriteAllText(Path.Combine(_webRoot.Path, "main-ABC123.js"), "console.log('nexus');");
        File.WriteAllText(Path.Combine(_webRoot.Path, "styles-ABC123.css"), "body{}");
    }

    [Theory]
    [InlineData("/main-ABC123.js", "text/javascript")]
    [InlineData("/styles-ABC123.css", "text/css")]
    public async Task Assets_AreServedWithTheirOwnContentType(string path, string contentType)
    {
        await using var factory = new NexusApiFactory { WebRoot = _webRoot.Path };
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("immutable", response.Headers.CacheControl?.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/mestre/campanhas/123")]
    [InlineData("/entrar/ABCD-2345")]
    public async Task ClientRoutes_FallBackToIndex(string path)
    {
        await using var factory = new NexusApiFactory { WebRoot = _webRoot.Path };
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("nx-root", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.True(response.Headers.CacheControl?.NoCache);
    }

    [Fact]
    public async Task UnknownApiRoute_IsNotSwallowedByTheClient()
    {
        await using var factory = new NexusApiFactory { WebRoot = _webRoot.Path };
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public void Dispose() => _webRoot.Dispose();
}
