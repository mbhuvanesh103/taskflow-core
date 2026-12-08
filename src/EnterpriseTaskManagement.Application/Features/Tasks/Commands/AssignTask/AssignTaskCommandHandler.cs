using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.AssignTask;

public sealed class AssignTaskCommandHandler
    : IRequestHandler<AssignTaskCommand, TaskSummary>
{
    private readonly ITaskRepository _tasks;
    private readonly IUserRepository _users;
    private readonly TaskAccessService _access;

    public AssignTaskCommandHandler(
        ITaskRepository tasks,
        IUserRepository users,
        TaskAccessService access)
    {
        _tasks = tasks;
        _users = users;
        _access = access;
    }

    public async Task<TaskSummary> Handle(
        AssignTaskCommand request,
        CancellationToken cancellationToken)
    {
        TaskItem task = await _access.GetManageableTaskAsync(
            request.PublicId,
            request.Caller,
            cancellationToken);

        if (request.AssignedUserId is { } assignee && assignee != Guid.Empty)
        {
            if (await _users.GetByPublicIdAsync(assignee.ToString("N"), cancellationToken) is null)
            {
                throw NotFoundException.For("User", assignee, "public identifier");
            }

            task.AssignTo(assignee);
        }
        else
        {
            task.Unassign();
        }

        await _tasks.SaveChangesAsync(cancellationToken);

        return TaskSummary.FromTask(task);
    }
}
