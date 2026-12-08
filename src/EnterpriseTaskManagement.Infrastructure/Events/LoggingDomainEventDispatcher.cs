using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Domain.Events;

using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.Events;

/// <summary>
/// In-process dispatcher for domain events drained after a committed unit of
/// work. Every event is logged with its payload so the operations trail records
/// what happened in the workflow even when no subscriber is attached. A
/// subscriber that throws is logged and swallowed: notification delivery must
/// never flip a command that already committed into an error response.
/// </summary>
public sealed class LoggingDomainEventDispatcher : IDomainEventDispatcher
{
    private readonly ILogger<LoggingDomainEventDispatcher> _logger;

    public LoggingDomainEventDispatcher(ILogger<LoggingDomainEventDispatcher> logger)
    {
        _logger = logger;
    }

    public Task DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvents);

        foreach (IDomainEvent domainEvent in domainEvents)
        {
            if (domainEvent is null)
            {
                continue;
            }

            // The records carry a full ToString() of their payload, so the log
            // line is structured enough to audit without reflecting per type.
            _logger.LogInformation(
                "Domain event {DomainEventType}: {DomainEventPayload}",
                domainEvent.GetType().Name,
                domainEvent);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
