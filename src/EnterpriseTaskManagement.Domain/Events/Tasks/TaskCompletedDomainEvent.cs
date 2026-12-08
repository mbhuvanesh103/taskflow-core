namespace EnterpriseTaskManagement.Domain.Events.Tasks;

/// <summary>Raised when a task reaches the terminal Completed state.</summary>
public sealed record TaskCompletedDomainEvent(
    Guid TaskPublicId,
    Guid ProjectPublicId,
    Guid? AssignedUserId,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
