using EnterpriseTaskManagement.Application.Common.Models;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.GetAllProjects;

/// <summary>
/// Envelope returned by <c>GET /api/Projects</c>. <see cref="Count"/> is the
/// number of rows after filters, while <see cref="TotalCount"/> is the
/// unfiltered directory size, so the UI can show an accurate "X of Y" figure
/// without issuing another request.
/// </summary>
public sealed record GetAllProjectsResponse(
    IReadOnlyList<ProjectSummary> Projects,
    int Count,
    int TotalCount);
