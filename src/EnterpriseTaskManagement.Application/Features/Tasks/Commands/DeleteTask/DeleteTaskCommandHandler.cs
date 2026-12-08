using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.DeleteTask;

public sealed class DeleteTaskCommandHandler
    : IRequestHandler<DeleteTaskCommand, DeleteTaskResponse>
{
    private readonly ITaskRepository _tasks;
    private readonly TaskAccessService _access;

    public DeleteTaskCommandHandler(ITaskRepository tasks, TaskAccessService access)
    {
        _tasks = tasks;
        _access = access;
    }

    public async Task<DeleteTaskResponse> Handle(
        DeleteTaskCommand request,
        CancellationToken cancellationToken)
    {
        TaskItem task = await _access.GetManageableTaskAsync(
            request.PublicId,
            request.Caller,
            cancellationToken);

        task.Delete(request.DeletedBy);

        await _tasks.SaveChangesAsync(cancellationToken);

        return new DeleteTaskResponse(task.PublicId);
    }
}
