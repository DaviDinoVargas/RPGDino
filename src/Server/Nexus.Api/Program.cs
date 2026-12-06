using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using Nexus.Api.Endpoints;
using Nexus.Api.ErrorHandling;
using Nexus.Api.Hosting;
using Nexus.Api.Realtime;
using Nexus.Api.Security;
using Nexus.Application;
using Nexus.Application.Abstractions;
using Nexus.Domain.Identity;
using Nexus.Domain.Rooms;
using Nexus.Infrastructure;
using Nexus.Infrastructure.Hosting;
using Nexus.Infrastructure.Persistence;
using Nexus.Infrastructure.Storage;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddCommandLine(args, ServerOptions.SwitchMappings);

var paths = NexusPaths.Resolve(builder.Configuration[ServerOptions.DataDirectory]);
paths.EnsureCreated();
var hostSettings = HostSettingsStore.Load(Path.Combine(paths.Settings, "host.json"));
var portOverride = int.TryParse(builder.Configuration[ServerOptions.Port], out var p) ? p : (int?)null;
var listenUrl = ServerOptions.ListenUrl(hostSettings, portOverride);
builder.WebHost.UseUrls(listenUrl);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .WriteTo.File(
        Path.Combine(paths.Logs, "nexus-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14,
        formatProvider: CultureInfo.InvariantCulture));

builder.Services.AddInfrastructure(paths);
builder.Services.AddApplication();
builder.Services.AddNexusSecurity();
builder.Services.AddSingleton<IServerRuntime>(new ServerRuntime(portOverride ?? hostSettings.Port, hostSettings.ListenOnLan));

// Iniciado pelo aplicativo desktop: acompanha o processo pai e desliga junto com ele.
if (builder.Configuration.GetValue<int?>(ServerOptions.ParentPid) is { } parentPid)
{
    builder.Services.AddHostedService(sp => new ParentProcessWatchdog(
        parentPid,
        sp.GetRequiredService<IHostApplicationLifetime>(),
        sp.GetRequiredService<ILogger<ParentProcessWatchdog>>()));
}
builder.Services.AddSingleton<ConnectionRegistry>();
builder.Services.AddSingleton<IPresenceTracker>(sp => sp.GetRequiredService<ConnectionRegistry>());
builder.Services.AddScoped<RoomNotifications>();
builder.Services.AddScoped<IDomainEventSubscriber<ParticipantJoinRequested>>(sp => sp.GetRequiredService<RoomNotifications>());
builder.Services.AddScoped<IDomainEventSubscriber<ParticipantDecided>>(sp => sp.GetRequiredService<RoomNotifications>());
builder.Services.AddScoped<IDomainEventSubscriber<RoomStatusChanged>>(sp => sp.GetRequiredService<RoomNotifications>());
builder.Services.AddScoped<IDomainEventSubscriber<RoomCodeRegenerated>>(sp => sp.GetRequiredService<RoomNotifications>());
builder.Services.AddScoped<IDomainEventSubscriber<ParticipantPermissionsChanged>>(sp => sp.GetRequiredService<RoomNotifications>());
builder.Services.AddScoped<IDomainEventSubscriber<IdentityRevoked>, IdentityNotifications>();
builder.Services.AddSignalR(options => options.MaximumReceiveMessageSize = 64 * 1024)
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseExceptionHandler();
app.UseNexusSecurityHeaders();
app.UseSerilogRequestLogging();
var webClient = app.UseWebClientFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>(ServerOptions.ExposeApiDocs))
{
    app.MapOpenApi();
    app.MapScalarApiReference("/api/docs");
}

var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
app.MapGet("/api/health", (IHostSettingsStore settings) => Results.Ok(new
    {
        status = "ok",
        version,
        productName = settings.Current.ProductName,
        language = settings.Current.Language,
    }))
    .WithName("Health")
    .WithTags("Servidor");

app.MapIdentityEndpoints();
app.MapCampaignEndpoints();
app.MapRoomEndpoints();
app.MapHostEndpoints();
app.MapAdministrationEndpoints();
app.MapHub<TableHub>(TableHub.Path);

app.MapWebClientFallback(webClient);

// Linha lida pelo aplicativo desktop para saber quando abrir a janela.
app.Lifetime.ApplicationStarted.Register(() =>
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"NEXUS_READY http://127.0.0.1:{portOverride ?? hostSettings.Port}")));

await app.RunAsync();

/// <summary>Ponto de entrada exposto para os testes de integração.</summary>
public partial class Program;
