using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Projects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.GetAllProjects;

public sealed class GetAllProjectsQueryHandler
    : IRequestHandler<GetAllProjectsQuery, GetAllProjectsResponse>
{
    private readonly IProjectRepository _projects;

    public GetAllProjectsQueryHandler(IProjectRepository projects)
    {
        _projects = projects;
    }

    public async Task<GetAllProjectsResponse> Handle(
        GetAllProjectsQuery request,
        CancellationToken cancellationToken)
    {
        List<Project> projects = await _projects.SearchAsync(
            request.Search,
            request.Status,
            request.DepartmentId,
            request.ManagerId,
            cancellationToken);

        int totalCount = await _projects.CountAsync(cancellationToken);

        var summaries = projects
            .Select(ProjectSummary.FromProject)
            .ToList();

        return new GetAllProjectsResponse(summaries, summaries.Count, totalCount);
    }
}
