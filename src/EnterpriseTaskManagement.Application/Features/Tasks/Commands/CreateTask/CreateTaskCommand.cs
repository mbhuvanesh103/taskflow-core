using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.CreateTask;

public sealed record CreateTaskCommand(
    string Title,
    Guid ProjectId,
    string? Description,
    Guid? AssignedUserId,
    string Priority,
    DateTimeOffset? DueDateUtc,
    CallerContext Caller
) : IRequest<TaskSummary>;
