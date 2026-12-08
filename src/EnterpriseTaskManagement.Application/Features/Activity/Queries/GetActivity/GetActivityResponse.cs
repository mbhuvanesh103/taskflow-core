using EnterpriseTaskManagement.Application.Common.Models;

namespace EnterpriseTaskManagement.Application.Features.Activity.Queries.GetActivity;

/// <summary>
/// Envelope returned by <c>GET /api/Activity</c>: <see cref="Count"/> rows are
/// the page actually returned while <see cref="TotalCount"/> is the number of
/// entries the feed produced for the request's entity filter, before the
/// page limit cut it down.
/// </summary>
public sealed record GetActivityResponse(
    IReadOnlyList<ActivityEntry> Activities,
    int Count,
    int TotalCount);
