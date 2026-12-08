namespace EnterpriseTaskManagement.Application.Common.Models;

/// <summary>
/// A derived notification: never stored, always computed from the caller's
/// current real data. Rows are anchored to an entity the caller can reach
/// (a task or a project) and carry the instant the notification is about.
/// </summary>
/// <param name="Type">Stable discriminator: <c>overdue-task</c>, <c>due-soon-task</c> or <c>project-past-target-end</c>.</param>
/// <param name="Severity">Broad ordering hint: <c>high</c>, <c>medium</c> or <c>low</c>.</param>
/// <param name="Message">Short human-readable summary.</param>
/// <param name="EntityType">Either <c>task</c> or <c>project</c>.</param>
/// <param name="EntityPublicId">Public id of the entity the notification points to.</param>
/// <param name="EntityLabel">Display label of the entity (task title or project name/code).</param>
/// <param name="TimestampUtc">The instant the notification is anchored to (due date or target end).</param>
public sealed record NotificationItem(
    string Type,
    string Severity,
    string Message,
    string EntityType,
    Guid EntityPublicId,
    string EntityLabel,
    DateTimeOffset TimestampUtc);
