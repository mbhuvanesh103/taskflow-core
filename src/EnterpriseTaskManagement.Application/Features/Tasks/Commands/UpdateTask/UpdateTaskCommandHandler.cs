using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.UpdateTask;

public sealed class UpdateTaskCommandHandler
    : IRequestHandler<UpdateTaskCommand, TaskSummary>
{
    private readonly ITaskRepository _tasks;
    private readonly TaskAccessService _access;

    public UpdateTaskCommandHandler(ITaskRepository tasks, TaskAccessService access)
    {
        _tasks = tasks;
        _access = access;
    }

    public async Task<TaskSummary> Handle(
        UpdateTaskCommand request,
        CancellationToken cancellationToken)
    {
        TaskItem task = await _access.GetManageableTaskAsync(
            request.PublicId,
            request.Caller,
            cancellationToken);

        TaskPriority priority = EnumValue.Parse<TaskPriority>(request.Priority, "Task priority");

        // Descriptive fields only: assignment and status have dedicated use cases.
        task.Update(request.Title, request.Description, priority, request.DueDateUtc);

        await _tasks.SaveChangesAsync(cancellationToken);

        return TaskSummary.FromTask(task);
    }
}
