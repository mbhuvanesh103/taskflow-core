using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Commands.CreateUser;

/// <summary>
/// Creates a user. <paramref name="Role"/> and <paramref name="Password"/> are
/// optional so existing callers keep the least-privileged default (an active
/// employee without a credential). Provisioning an administrator supplies both;
/// the password is hashed by the application before it reaches the Domain.
/// <paramref name="IsActive"/> defaults to active, matching the domain factory.
/// <paramref name="Caller"/> is supplied by the API from the validated JWT and is
/// checked again in the handler so role assignment can never be escalated by a
/// non-administrator through another entry point.
/// </summary>
public sealed record CreateUserCommand(
    string FirstName,
    string LastName,
    string Email,
    string EmployeeCode,
    Guid DepartmentId,
    UserRole? Role = null,
    string? Password = null,
    bool? IsActive = null,
    CallerContext? Caller = null
) : IRequest<Common.Models.UserSummary>;
