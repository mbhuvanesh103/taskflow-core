using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Commands.DeleteDepartment;

public sealed class DeleteDepartmentCommandHandler
    : IRequestHandler<DeleteDepartmentCommand, DeleteDepartmentResponse>
{
    private readonly IDepartmentRepository _departments;
    private readonly IUserRepository _users;
    private readonly IProjectRepository _projects;

    public DeleteDepartmentCommandHandler(
        IDepartmentRepository departments,
        IUserRepository users,
        IProjectRepository projects)
    {
        _departments = departments;
        _users = users;
        _projects = projects;
    }

    public async Task<DeleteDepartmentResponse> Handle(
        DeleteDepartmentCommand request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.PublicId, out Guid publicId))
        {
            throw NotFoundException.For("Department", request.PublicId, "public identifier");
        }

        var department = await _departments.GetByPublicIdAsync(publicId, cancellationToken);

        if (department is null)
        {
            throw NotFoundException.For("Department", request.PublicId, "public identifier");
        }

        // A department that still has members or projects must never be
        // removed: doing so would orphan them (the foreign keys are
        // restrict-by-design). Reassignment is an explicit operation, never a
        // silent side effect of a delete. Both figures are aggregate counts,
        // not row loads.
        int memberCount = await _users.CountAsync(publicId, cancellationToken);
        int projectCount = await _projects.CountByDepartmentAsync(publicId, cancellationToken);

        if (memberCount > 0 || projectCount > 0)
        {
            string reason = (memberCount > 0, projectCount > 0) switch
            {
                (true, true) => $"{memberCount} member(s) and {projectCount} project(s)",
                (true, false) => $"{memberCount} member(s)",
                _ => $"{projectCount} project(s)",
            };

            throw new ConflictException(
                $"Department still has {reason}. Move them to another department before deleting it.");
        }

        department.Delete(request.DeletedBy);

        await _departments.SaveChangesAsync(cancellationToken);

        return new DeleteDepartmentResponse(
            department.PublicId.ToString(),
            "Department deleted successfully.");
    }
}
