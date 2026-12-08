using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.DeleteTask;

public sealed record DeleteTaskCommand(
    string PublicId,
    string DeletedBy,
    CallerContext Caller
) : IRequest<DeleteTaskResponse>;
