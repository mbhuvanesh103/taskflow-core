using EnterpriseTaskManagement.Domain.Entities.Projects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.GetAllProjects;

/// <summary>
/// Lists projects for the directory. <paramref name="Search"/> matches name,
/// code or description; <paramref name="Status"/>, department and manager
/// narrow further. Every filter is applied by the server.
/// </summary>
public sealed record GetAllProjectsQuery(
    string? Search = null,
    ProjectStatus? Status = null,
    Guid? DepartmentId = null,
    Guid? ManagerId = null
) : IRequest<GetAllProjectsResponse>;
