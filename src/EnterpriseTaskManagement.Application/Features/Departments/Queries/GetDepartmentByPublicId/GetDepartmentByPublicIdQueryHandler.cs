using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Queries.GetDepartmentByPublicId;

public sealed class GetDepartmentByPublicIdQueryHandler
    : IRequestHandler<GetDepartmentByPublicIdQuery, DepartmentDetail>
{
    private readonly IDepartmentRepository _departments;
    private readonly IUserRepository _users;
    private readonly IProjectRepository _projects;

    public GetDepartmentByPublicIdQueryHandler(
        IDepartmentRepository departments,
        IUserRepository users,
        IProjectRepository projects)
    {
        _departments = departments;
        _users = users;
        _projects = projects;
    }

    public async Task<DepartmentDetail> Handle(
        GetDepartmentByPublicIdQuery request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.PublicId, out Guid publicId))
        {
            throw NotFoundException.For("Department", request.PublicId, "public identifier");
        }

        Department? department =
            await _departments.GetByPublicIdAsync(publicId, cancellationToken);

        if (department is null)
        {
            throw NotFoundException.For("Department", request.PublicId, "public identifier");
        }

        // Two aggregate counts, not a query per row: members and projects are
        // aggregated in single database round-trips.
        int activeEmployees = await _users.CountActiveByDepartmentAsync(
            publicId,
            cancellationToken);

        int projectCount = await _projects.CountByDepartmentAsync(
            publicId,
            cancellationToken);

        return DepartmentDetail.FromDepartment(department, activeEmployees, projectCount);
    }
}
