using EnterpriseTaskManagement.Application.Common.Models;

namespace EnterpriseTaskManagement.Application.Features.Users.Queries.GetAllUsers;

/// <summary>
/// Envelope returned by <c>GET /api/Users</c>. <see cref="Count"/> is the number
/// of rows after filters, while <see cref="TotalCount"/> is the unfiltered
/// directory size inside the department scope, so the UI can show an accurate
/// "X of Y" figure without issuing another request.
/// </summary>
public sealed record GetAllUsersResponse(
    IReadOnlyList<UserSummary> Users,
    int Count,
    int TotalCount);
