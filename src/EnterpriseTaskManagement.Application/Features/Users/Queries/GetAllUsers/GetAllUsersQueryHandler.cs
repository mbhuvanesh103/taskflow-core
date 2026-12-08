using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Queries.GetAllUsers;

public sealed class GetAllUsersQueryHandler
    : IRequestHandler<GetAllUsersQuery, GetAllUsersResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;

    public GetAllUsersQueryHandler(
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
    }

    public async Task<GetAllUsersResponse> Handle(
        GetAllUsersQuery request,
        CancellationToken cancellationToken)
    {
        List<User> users = await _userRepository.SearchAsync(
            request.DepartmentId,
            request.Search,
            request.Role,
            request.IsActive,
            cancellationToken);

        int totalCount = await _userRepository.CountAsync(
            request.DepartmentId,
            cancellationToken);

        // One lookup for the whole page: the summary carries the department name
        // but the directory never issues a query per row.
        List<Department> departments = await _departmentRepository.GetAllAsync(cancellationToken);
        Dictionary<Guid, string> departmentNames = departments
            .ToDictionary(department => department.PublicId, department => department.Name);

        List<UserSummary> summaries = users
            .Select(user => UserSummary.FromUser(
                user,
                departmentNames.GetValueOrDefault(user.DepartmentId)))
            .ToList();

        return new GetAllUsersResponse(summaries, summaries.Count, totalCount);
    }
}
