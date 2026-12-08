using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Commands.CreateDepartment;

public sealed record CreateDepartmentCommand(
    string Name,
    string Code,
    string? Description,
    bool IsActive = true
) : IRequest<Common.Models.DepartmentSummary>;
