namespace LeaveTrack.Domain.Common;

/// <summary>
/// Base class for aggregate roots. Aggregates are the only entities
/// repositories load/save directly, and they are the transactional
/// consistency boundary for their invariants.
/// </summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Optimistic concurrency token. Repositories filter an update by the
    /// version they loaded and bump it atomically in the same write — if
    /// someone else saved a change in between, the write matches zero
    /// documents and the repository throws instead of silently
    /// overwriting the other change (a "lost update").
    /// </summary>
    public int Version { get; private set; }

    protected AggregateRoot() { }
    protected AggregateRoot(Guid id) : base(id) { }

    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    /// <summary>
    /// Called by infrastructure after events have been dispatched,
    /// so the same events aren't published twice.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    /// <summary>
    /// Called by the repository immediately before persisting an update —
    /// not meant to be called from Application/domain logic. Exposed as
    /// public because Infrastructure (a separate project) needs to call
    /// it; there's no C# access modifier that fits "repositories only"
    /// without a lot of extra ceremony for a project this size.
    /// </summary>
    public void IncrementVersion() => Version++;
}
