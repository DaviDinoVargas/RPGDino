using Microsoft.AspNetCore.SignalR;
using Nexus.Application.Abstractions;
using Nexus.Domain.Identity;

namespace Nexus.Api.Realtime;

/// <summary>Ao revogar uma identidade, avisa o navegador e derruba todas as conexões dela.</summary>
internal sealed class IdentityNotifications(IHubContext<TableHub> hub, ConnectionRegistry registry) : IDomainEventSubscriber<IdentityRevoked>
{
    public async Task HandleAsync(IdentityRevoked domainEvent, CancellationToken cancellationToken)
    {
        await hub.Clients.Group(TableHub.IdentityGroup(domainEvent.IdentityId))
            .SendAsync(HubEvents.AccessRevoked, new AccessRevokedMessage(Guid.Empty, "identidade_revogada"), cancellationToken);
        registry.AbortIdentity(domainEvent.IdentityId);
    }
}
