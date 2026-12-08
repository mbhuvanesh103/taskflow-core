using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Commands.CreateDepartment;

public sealed class CreateDepartmentCommandHandler
    : IRequestHandler<CreateDepartmentCommand, DepartmentSummary>
{
    private readonly IDepartmentRepository _departments;

    public CreateDepartmentCommandHandler(IDepartmentRepository departments)
    {
        _departments = departments;
    }

    public async Task<DepartmentSummary> Handle(
        CreateDepartmentCommand request,
        CancellationToken cancellationToken)
    {
        string normalizedCode = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
        string normalizedName = (request.Name ?? string.Empty).Trim();

        if (await _departments.CodeExistsAsync(normalizedCode, null, cancellationToken))
        {
            throw ConflictException.Duplicate("Department", "code", normalizedCode);
        }

        // Display names must be unique too: departments share one real-world
        // identity and duplicate names make pickers ambiguous.
        if (normalizedName.Length > 0
            && await _departments.NameExistsAsync(normalizedName, null, cancellationToken))
        {
            throw ConflictException.Duplicate("Department", "name", normalizedName);
        }

        var department = Department.Create(
            normalizedName,
            normalizedCode,
            request.Description,
            request.IsActive);

        await _departments.AddAsync(department, cancellationToken);
        await _departments.SaveChangesAsync(cancellationToken);

        return DepartmentSummary.FromDepartment(department);
    }
}
