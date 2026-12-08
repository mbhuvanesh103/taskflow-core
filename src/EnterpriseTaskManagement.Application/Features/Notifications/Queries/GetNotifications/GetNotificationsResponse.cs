using EnterpriseTaskManagement.Application.Common.Models;

namespace EnterpriseTaskManagement.Application.Features.Notifications.Queries.GetNotifications;

/// <summary>
/// Envelope returned by <c>GET /api/Notifications</c>, mirrored exactly by the
/// frontend: <c>{ notifications, count }</c>.
/// </summary>
public sealed record GetNotificationsResponse(
    IReadOnlyList<NotificationItem> Notifications,
    int Count);
