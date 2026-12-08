using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Projects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.GetProjectByPublicId;

public sealed class GetProjectByPublicIdQueryHandler
    : IRequestHandler<GetProjectByPublicIdQuery, ProjectDetail>
{
    private readonly IProjectRepository _projects;
    private readonly ITaskRepository _tasks;

    public GetProjectByPublicIdQueryHandler(
        IProjectRepository projects,
        ITaskRepository tasks)
    {
        _projects = projects;
        _tasks = tasks;
    }

    public async Task<ProjectDetail> Handle(
        GetProjectByPublicIdQuery request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.PublicId, out Guid publicId) || publicId == Guid.Empty)
        {
            throw NotFoundException.For("Project", request.PublicId, "public identifier");
        }

        Project? project = await _projects.GetByPublicIdAsync(publicId, cancellationToken);

        if (project is null)
        {
            throw NotFoundException.For("Project", request.PublicId, "public identifier");
        }

        // One grouped aggregate for all task figures — never a query per row.
        ProjectTaskCounts counts = await _tasks.GetProjectTaskCountsAsync(
            publicId,
            DateTimeOffset.UtcNow,
            cancellationToken);

        return ProjectDetail.FromProject(project, counts);
    }
}
