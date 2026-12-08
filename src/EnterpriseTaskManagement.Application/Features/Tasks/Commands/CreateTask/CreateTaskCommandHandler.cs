using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.CreateTask;

public sealed class CreateTaskCommandHandler
    : IRequestHandler<CreateTaskCommand, TaskSummary>
{
    private readonly ITaskRepository _tasks;
    private readonly IUserRepository _users;
    private readonly TaskAccessService _access;

    public CreateTaskCommandHandler(
        ITaskRepository tasks,
        IUserRepository users,
        TaskAccessService access)
    {
        _tasks = tasks;
        _users = users;
        _access = access;
    }

    public async Task<TaskSummary> Handle(
        CreateTaskCommand request,
        CancellationToken cancellationToken)
    {
        CallerContext caller = request.Caller;

        // Enforces Admin-all / Manager-led-projects before anything is written.
        await _access.GetManageableProjectAsync(request.ProjectId, caller, cancellationToken);

        if (request.AssignedUserId is { } assignee && assignee != Guid.Empty)
        {
            if (await _users.GetByPublicIdAsync(assignee.ToString("N"), cancellationToken) is null)
            {
                throw NotFoundException.For("User", assignee, "public identifier");
            }
        }

        TaskPriority priority = EnumValue.Parse<TaskPriority>(request.Priority, "Task priority");

        TaskItem task = TaskItem.Create(
            request.Title,
            request.ProjectId,
            request.Description,
            request.AssignedUserId,
            priority,
            request.DueDateUtc);

        await _tasks.AddAsync(task, cancellationToken);
        await _tasks.SaveChangesAsync(cancellationToken);

        return TaskSummary.FromTask(task);
    }
}
