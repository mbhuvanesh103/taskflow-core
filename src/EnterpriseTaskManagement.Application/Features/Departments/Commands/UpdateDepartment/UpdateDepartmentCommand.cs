using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Commands.UpdateDepartment;

public sealed record UpdateDepartmentCommand(
    string PublicId,
    string Name,
    string Code,
    string? Description,
    bool IsActive
) : IRequest<Common.Models.DepartmentSummary>;
