using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;

public sealed record UpdateProjectCommand(
    string PublicId,
    string Name,
    string Code,
    Guid DepartmentId,
    Guid ManagerId,
    string? Description,
    string Status,
    DateTimeOffset? StartDateUtc,
    DateTimeOffset? TargetEndDateUtc,
    CallerContext Caller
) : IRequest<ProjectSummary>;
