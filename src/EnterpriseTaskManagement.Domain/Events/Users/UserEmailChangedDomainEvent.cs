using EnterpriseTaskManagement.Domain.Common;

namespace EnterpriseTaskManagement.Domain.Events.Users;

/// <summary>Raised when a user's email address is changed.</summary>
public sealed record UserEmailChangedDomainEvent(
    Guid UserPublicId,
    string PreviousEmail,
    string Email,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
