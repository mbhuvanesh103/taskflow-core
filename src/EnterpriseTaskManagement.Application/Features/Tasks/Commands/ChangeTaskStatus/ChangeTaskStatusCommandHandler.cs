using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.ChangeTaskStatus;

public sealed class ChangeTaskStatusCommandHandler
    : IRequestHandler<ChangeTaskStatusCommand, TaskSummary>
{
    private readonly ITaskRepository _tasks;
    private readonly TaskAccessService _access;

    public ChangeTaskStatusCommandHandler(ITaskRepository tasks, TaskAccessService access)
    {
        _tasks = tasks;
        _access = access;
    }

    public async Task<TaskSummary> Handle(
        ChangeTaskStatusCommand request,
        CancellationToken cancellationToken)
    {
        // Visible-scope check: Admin/Manager on led projects, Employee on own tasks.
        TaskItem task = await _access.GetVisibleTaskAsync(
            request.PublicId,
            request.Caller,
            cancellationToken);

        TaskItemStatus status = EnumValue.Parse<TaskItemStatus>(request.Status, "Task status");

        task.ChangeStatus(status);

        await _tasks.SaveChangesAsync(cancellationToken);

        return TaskSummary.FromTask(task);
    }
}
