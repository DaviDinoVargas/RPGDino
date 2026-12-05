using Nexus.SharedKernel;

namespace Nexus.Application.Abstractions;

/// <summary>Reage a um evento de domínio depois que a transação foi confirmada.</summary>
public interface IDomainEventSubscriber<in TEvent>
    where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IReadOnlyCollection<IDomainEvent> events, CancellationToken cancellationToken);
}
