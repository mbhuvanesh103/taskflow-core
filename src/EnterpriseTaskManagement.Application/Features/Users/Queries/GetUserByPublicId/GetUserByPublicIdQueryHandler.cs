using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Queries.GetUserByPublicId;

public sealed class GetUserByPublicIdQueryHandler
    : IRequestHandler<GetUserByPublicIdQuery, UserSummary>
{
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;

    public GetUserByPublicIdQueryHandler(
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
    }

    public async Task<UserSummary> Handle(
        GetUserByPublicIdQuery request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByPublicIdAsync(
            request.PublicId,
            cancellationToken);

        if (user is null)
        {
            throw NotFoundException.For("User", request.PublicId, "public identifier");
        }

        Department? department = await _departmentRepository.GetByPublicIdAsync(
            user.DepartmentId,
            cancellationToken);

        return UserSummary.FromUser(user, department?.Name);
    }
}
