namespace EnterpriseTaskManagement.Domain.Events.Tasks;

/// <summary>Raised when a task is assigned to a user.</summary>
public sealed record TaskAssignedDomainEvent(
    Guid TaskPublicId,
    Guid ProjectPublicId,
    Guid AssignedUserId,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
