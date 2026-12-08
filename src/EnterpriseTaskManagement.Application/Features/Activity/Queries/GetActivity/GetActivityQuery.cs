using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Activity.Queries.GetActivity;

/// <summary>
/// Reads the audit activity feed. Administrator-only: the feed crosses every
/// aggregate and includes soft-deleted rows, which is exactly the history a
/// workspace operator needs and nothing a lower role should see.
/// <paramref name="EntityType"/> narrows to one aggregate family
/// (<c>user</c>, <c>department</c>, <c>project</c>, <c>task</c>);
/// <paramref name="Limit"/> caps the page (1-100, default 50).
/// </summary>
public sealed record GetActivityQuery(
    string? EntityType,
    int? Limit,
    CallerContext Caller) : IRequest<GetActivityResponse>;
