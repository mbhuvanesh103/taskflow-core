using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Queries.GetAllUsers;

/// <summary>
/// Lists users for the directory. <paramref name="DepartmentId"/> is the
/// department public id supplied by <c>?departmentId=</c>; the remaining values
/// map to the optional <c>search</c>, <c>role</c> and <c>isActive</c> query
/// string filters. Every filter is applied by the server.
/// </summary>
public sealed record GetAllUsersQuery(
    Guid? DepartmentId = null,
    string? Search = null,
    UserRole? Role = null,
    bool? IsActive = null
) : IRequest<GetAllUsersResponse>;
