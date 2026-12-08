using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Notifications.Queries.GetNotifications;

/// <summary>
/// Computes the caller's notifications from current real data. The caller's
/// scope decides what can appear: an Administrator sees workforce-wide
/// notifications, a Manager sees only from projects they lead, an Employee only
/// from tasks assigned to themselves.
/// </summary>
public sealed record GetNotificationsQuery(CallerContext Caller) : IRequest<GetNotificationsResponse>;
