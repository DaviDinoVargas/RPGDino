namespace Nexus.SharedKernel;

/// <summary>
/// Raiz de agregado. Controla a versão otimista e acumula eventos de domínio
/// que são publicados somente após a gravação bem-sucedida.
/// </summary>
public abstract class AggregateRoot<TId> : Entity<TId>, IHasDomainEvents
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>Versão do estado; incrementada a cada alteração aceita.</summary>
    public long Version { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    /// <summary>Marca uma alteração de estado aceita.</summary>
    protected void Touch() => Version++;

    /// <summary>Garante que o cliente agiu sobre a versão atual do agregado.</summary>
    public void EnsureVersion(long? expectedVersion)
    {
        if (expectedVersion is { } expected && expected != Version)
        {
            throw new ConcurrencyConflictException(GetType().Name, expected, Version);
        }
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
