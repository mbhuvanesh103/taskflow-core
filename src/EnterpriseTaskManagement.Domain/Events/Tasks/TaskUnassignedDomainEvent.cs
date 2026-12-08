namespace EnterpriseTaskManagement.Domain.Events.Tasks;

/// <summary>Raised when a task's assignee is removed (unassigned).</summary>
public sealed record TaskUnassignedDomainEvent(
    Guid TaskPublicId,
    Guid ProjectPublicId,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
