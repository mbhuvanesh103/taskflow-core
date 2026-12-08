using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetTaskByPublicId;

public sealed class GetTaskByPublicIdQueryHandler
    : IRequestHandler<GetTaskByPublicIdQuery, TaskSummary>
{
    private readonly TaskAccessService _access;

    public GetTaskByPublicIdQueryHandler(TaskAccessService access)
    {
        _access = access;
    }

    public async Task<TaskSummary> Handle(
        GetTaskByPublicIdQuery request,
        CancellationToken cancellationToken)
    {
        TaskItem task = await _access.GetVisibleTaskAsync(
            request.PublicId,
            request.Caller,
            cancellationToken);

        return TaskSummary.FromTask(task);
    }
}
