using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetTaskByPublicId;

public sealed record GetTaskByPublicIdQuery(
    string PublicId,
    CallerContext Caller
) : IRequest<TaskSummary>;
