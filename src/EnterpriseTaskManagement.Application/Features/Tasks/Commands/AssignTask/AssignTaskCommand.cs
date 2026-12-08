using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.AssignTask;

public sealed record AssignTaskCommand(
    string PublicId,
    Guid? AssignedUserId,
    CallerContext Caller
) : IRequest<TaskSummary>;
