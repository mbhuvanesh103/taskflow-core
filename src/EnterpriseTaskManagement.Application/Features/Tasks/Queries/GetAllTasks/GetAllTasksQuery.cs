using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetAllTasks;

/// <summary>
/// Lists tasks for the directory. <paramref name="Search"/> matches title or
/// description; <paramref name="Status"/> and <paramref name="Priority"/>
/// narrow further; project and assignee stay available for the project page.
/// Every filter is applied by the server on top of the caller's scope.
/// </summary>
public sealed record GetAllTasksQuery(
    string? Search = null,
    TaskItemStatus? Status = null,
    TaskPriority? Priority = null,
    Guid? ProjectId = null,
    Guid? AssignedUserId = null,
    CallerContext Caller = null!
) : IRequest<GetAllTasksResponse>;
