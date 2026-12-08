using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.UpdateTask;

public sealed record UpdateTaskCommand(
    string PublicId,
    string Title,
    string? Description,
    string Priority,
    DateTimeOffset? DueDateUtc,
    CallerContext Caller
) : IRequest<TaskSummary>;
