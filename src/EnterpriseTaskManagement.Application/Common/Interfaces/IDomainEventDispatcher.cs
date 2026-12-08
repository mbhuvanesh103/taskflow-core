using EnterpriseTaskManagement.Domain.Events;

namespace EnterpriseTaskManagement.Application.Common.Interfaces;

/// <summary>
/// Publishes the domain events drained from aggregates after a successful unit
/// of work. Concrete transport is an infrastructure concern; the Application
/// layer only guarantees that events are collected and handed over post-commit,
/// never mid-command.
/// </summary>
public interface IDomainEventDispatcher
{
    /// <summary>Delivers the events drained from one committed unit of work.</summary>
    Task DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken);
}
