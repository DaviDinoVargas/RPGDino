using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nexus.Application.Abstractions;
using Nexus.SharedKernel;

namespace Nexus.Infrastructure;

internal sealed partial class DomainEventDispatcher(IServiceProvider services, ILogger<DomainEventDispatcher> logger)
    : IDomainEventDispatcher
{
    public async Task DispatchAsync(IReadOnlyCollection<IDomainEvent> events, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in events)
        {
            var handlerType = typeof(IDomainEventSubscriber<>).MakeGenericType(domainEvent.GetType());
            var handle = handlerType.GetMethod(nameof(IDomainEventSubscriber<IDomainEvent>.HandleAsync))!;
            foreach (var handler in services.GetServices(handlerType))
            {
                try
                {
                    await (Task)handle.Invoke(handler, [domainEvent, cancellationToken])!;
                }
#pragma warning disable CA1031 // Uma falha de notificação não deve desfazer a operação já gravada.
                catch (Exception ex)
#pragma warning restore CA1031
                {
                    LogHandlerFailure(logger, ex, domainEvent.GetType().Name);
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Falha ao tratar o evento de domínio {EventName}.")]
    private static partial void LogHandlerFailure(ILogger logger, Exception exception, string eventName);
}
