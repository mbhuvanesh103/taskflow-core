using EnterpriseTaskManagement.Domain.Entities.Users;

namespace EnterpriseTaskManagement.Application.Common.Security;

/// <summary>
/// Server-derived identity of the caller. It is built from the validated JWT
/// claims in the API layer, never from request bodies, so clients cannot claim
/// a role or a user id.
/// </summary>
public sealed record CallerContext(Guid PublicId, UserRole Role)
{
    public bool IsAdmin => Role == UserRole.Admin;

    public bool IsManager => Role == UserRole.Manager;

    public bool IsEmployee => Role == UserRole.Employee;
}
