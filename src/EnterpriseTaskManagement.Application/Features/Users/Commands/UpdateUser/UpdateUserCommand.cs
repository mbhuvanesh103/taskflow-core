using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Commands.UpdateUser;

/// <summary>
/// Updates a user profile and access settings. <paramref name="Caller"/> is
/// derived from the validated JWT in the API layer, never from the request body,
/// so the handler can enforce the administrator-only rule and the active-admin
/// invariant independently of the endpoint policy.
/// <paramref name="EmployeeCode"/> is optional: when omitted the existing code is
/// preserved. When supplied it is validated and checked for uniqueness.
/// </summary>
public sealed record UpdateUserCommand(
    string PublicId,
    string FirstName,
    string LastName,
    string Email,
    Guid DepartmentId,
    bool? IsActive = null,
    UserRole? Role = null,
    string? EmployeeCode = null,
    CallerContext? Caller = null
) : IRequest<Common.Models.UserSummary>;
