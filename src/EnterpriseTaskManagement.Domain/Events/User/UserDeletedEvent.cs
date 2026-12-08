using EnterpriseTaskManagement.Domain.Common;

namespace EnterpriseTaskManagement.Domain.Events.User;

public sealed class UserDeletedEvent : IDomainEvent
{
    public string UserPublicId { get; }

    public UserDeletedEvent(string userPublicId)
    {
        UserPublicId = userPublicId;
    }
}
