using EnterpriseTaskManagement.Application.Common.Models;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetAllTasks;

/// <summary>
/// Envelope returned by <c>GET /api/Tasks</c>. Mirrors the frontend's
/// <c>GetAllTasksResponse</c> exactly: <c>{ tasks, count, totalCount }</c>.
/// <see cref="Count"/> is the number of rows after the caller's scope and the
/// directory filters, while <see cref="TotalCount"/> is the unfiltered task
/// total, so the UI can show an accurate "X of Y" figure without another
/// request.
/// </summary>
public sealed record GetAllTasksResponse(
    IReadOnlyList<TaskSummary> Tasks,
    int Count,
    int TotalCount);
