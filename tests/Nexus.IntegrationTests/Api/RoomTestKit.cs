using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace Nexus.IntegrationTests.Api;

internal sealed record RoomDto(Guid Id, string Name, string AccessCode, string Status, long Version, List<ParticipantDto> Participants);

internal sealed record ParticipantDto(Guid Id, Guid IdentityId, string DisplayName, string Role, string Status, bool Online, List<string> EffectivePermissions);

internal sealed record JoinDto(Guid RoomId, Guid ParticipantId, string Status, string Role);

internal sealed record SessionTokenDto(Guid RoomId, Guid ParticipantId, string Role, List<string> Permissions, string AccessToken);

internal sealed record MemberDto(Guid ParticipantId, string DisplayName, string Role, bool Online);

internal sealed record SelfDto(Guid ParticipantId, string Role, string Status, List<string> Permissions);

internal sealed record StateDto(Guid RoomId, string RoomName, string CampaignName, string Status, long Version, SelfDto Me, List<MemberDto> Members);

/// <summary>Conexão SignalR de teste que registra todas as mensagens recebidas.</summary>
internal sealed class HubProbe : IAsyncDisposable
{
    private readonly ConcurrentQueue<(string Event, JsonElement Payload)> _received = new();
    private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private HubProbe(HubConnection connection) => Connection = connection;

    public HubConnection Connection { get; }

    public Task Closed => _closed.Task;

    public static async Task<HubProbe> ConnectAsync(NexusApiFactory factory, string token)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "hubs/mesa"), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
        var probe = new HubProbe(connection);
        foreach (var name in new[] { "presencaAlterada", "salaAlterada", "pedidoDeEntrada", "decisaoDeEntrada", "acessoRevogado", "salaAdministrativaAtualizada" })
        {
            connection.On<JsonElement>(name, payload => probe._received.Enqueue((name, payload)));
        }

        connection.Closed += _ =>
        {
            probe._closed.TrySetResult();
            return Task.CompletedTask;
        };
        await connection.StartAsync();
        return probe;
    }

    public async Task<JsonElement> WaitForAsync(string eventName, Func<JsonElement, bool>? match = null, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            var hit = _received.FirstOrDefault(m => m.Event == eventName && (match?.Invoke(m.Payload) ?? true));
            if (hit.Event is not null)
            {
                return hit.Payload;
            }

            await Task.Delay(25);
        }

        throw new TimeoutException($"Evento '{eventName}' não recebido. Recebidos: {string.Join(", ", _received.Select(r => r.Event))}");
    }

    public async ValueTask DisposeAsync() => await Connection.DisposeAsync();
}

internal static class RoomTestKit
{
    public static async Task<(HttpClient Host, RoomDto Room)> HostWithRoomAsync(NexusApiFactory factory, object? settings = null)
    {
        var host = await factory.CreateHostClientAsync();
        var campaign = await CampaignTests.CreateAsync(host, "Ecos do Abismo");
        using var response = await host.PostAsJsonAsync($"/api/campanhas/{campaign.Id}/salas", settings ?? new { name = "Mesa principal", maxPlayers = 4 });
        response.EnsureSuccessStatusCode();
        return (host, (await response.Content.ReadFromJsonAsync<RoomDto>())!);
    }

    public static async Task<JoinDto> JoinAsync(HttpClient player, string code, string? password = null, bool asSpectator = false)
    {
        using var response = await player.PostAsJsonAsync("/api/entrada", new { code, password, asSpectator });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JoinDto>())!;
    }

    public static async Task<SessionTokenDto> OpenSessionAsync(HttpClient client, Guid roomId)
    {
        using var response = await client.PostAsync($"/api/salas/{roomId}/sessao", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SessionTokenDto>())!;
    }

    public static async Task<RoomDto> CommandAsync(HttpClient host, string path, Guid? operationId = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (operationId is { } id)
        {
            request.Headers.Add("Idempotency-Key", id.ToString());
        }

        using var response = await host.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RoomDto>())!;
    }

    public static string BearerOf(HttpClient client) => client.DefaultRequestHeaders.Authorization!.Parameter!;

    public static void UseToken(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
}
