using FluentValidation;
using Nexus.Api.Security;
using Nexus.Application.Abstractions;

namespace Nexus.Api.Endpoints;

internal static class HostEndpoints
{
    public static IEndpointRouteBuilder MapHostEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/anfitriao")
            .WithTags("Anfitrião")
            .RequireAuthorization(NexusClaims.HostPolicy);

        group.MapGet("/configuracoes", (IHostSettingsStore store, IServerRuntime runtime) =>
            TypedResults.Ok(new HostSettingsView(store.Current, runtime.Port, runtime.ListeningOnLan)));

        group.MapPut("/configuracoes", async (HostSettings request, IHostSettingsStore store, IServerRuntime runtime, CancellationToken ct) =>
        {
            await new HostSettingsValidator().ValidateAndThrowAsync(request, ct);
            await store.SaveAsync(request, ct);
            return TypedResults.Ok(new HostSettingsView(request, runtime.Port, runtime.ListeningOnLan));
        });

        group.MapGet("/rede", (INetworkAddressProvider network) => TypedResults.Ok(network.GetAddresses()));

        return app;
    }

    /// <summary>Configurações salvas e as que estão em uso; diferenças exigem reiniciar o servidor.</summary>
    internal sealed record HostSettingsView(HostSettings Settings, int ActivePort, bool ActiveListenOnLan)
    {
        public bool RestartRequired => Settings.Port != ActivePort || Settings.ListenOnLan != ActiveListenOnLan;
    }

    private sealed class HostSettingsValidator : AbstractValidator<HostSettings>
    {
        public HostSettingsValidator()
        {
            RuleFor(s => s.Port).InclusiveBetween(1024, 65535);
            RuleFor(s => s.PublicAddress).MaximumLength(253)
                .Must(a => a is null || !a.Any(char.IsWhiteSpace)).WithMessage("O endereço público não pode conter espaços.");
            RuleFor(s => s.Language).Must(l => l is "pt-BR" or "en").WithMessage("Idiomas disponíveis: pt-BR e en.");
            RuleFor(s => s.ProductName).NotEmpty().MaximumLength(60);
        }
    }
}
