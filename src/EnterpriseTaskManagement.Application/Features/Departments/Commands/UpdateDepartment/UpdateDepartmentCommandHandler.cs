using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Commands.UpdateDepartment;

public sealed class UpdateDepartmentCommandHandler
    : IRequestHandler<UpdateDepartmentCommand, DepartmentSummary>
{
    private readonly IDepartmentRepository _departments;

    public UpdateDepartmentCommandHandler(IDepartmentRepository departments)
    {
        _departments = departments;
    }

    public async Task<DepartmentSummary> Handle(
        UpdateDepartmentCommand request,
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

        string normalizedCode = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
        string normalizedName = (request.Name ?? string.Empty).Trim();

        // Uniqueness always excludes the department being renamed so an edit
        // that keeps its own name or code is accepted.
        bool renamesSelf = normalizedName.Length > 0
            && !string.Equals(department.Name, normalizedName, StringComparison.OrdinalIgnoreCase);

        if (renamesSelf
            && await _departments.NameExistsAsync(normalizedName, publicId, cancellationToken))
        {
            throw ConflictException.Duplicate("Department", "name", normalizedName);
        }

        if (await _departments.CodeExistsAsync(normalizedCode, publicId, cancellationToken))
        {
            throw ConflictException.Duplicate("Department", "code", normalizedCode);
        }

        department.Update(normalizedName, normalizedCode, request.Description, request.IsActive);

        await _departments.SaveChangesAsync(cancellationToken);

        return DepartmentSummary.FromDepartment(department);
    }
}
