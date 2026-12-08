namespace EnterpriseTaskManagement.Application.Common.Models;

/// <summary>
/// One entry of the audit activity feed, always derived from the real audit
/// stamps on the aggregates (created/modified/deleted-by values written by
/// persistence) — no synthesized or duplicated data. Entities are referenced by
/// their public id; labels are the display text of the moment they describe.
/// </summary>
/// <param name="EntityType">One of <c>user</c>, <c>department</c>, <c>project</c>, <c>task</c>.</param>
/// <param name="EntityPublicId">Public id of the entity the entry describes.</param>
/// <param name="EntityLabel">Display text (full name, department/project title or task title).</param>
/// <param name="Action">One of <c>created</c>, <c>updated</c>, <c>completed</c>, <c>deleted</c>.</param>
/// <param name="Actor">Audit attribution (email or public id of the acting principal), when recorded.</param>
/// <param name="TimestampUtc">The instant the action was stamped.</param>
public sealed record ActivityEntry(
    string EntityType,
    Guid EntityPublicId,
    string EntityLabel,
    string Action,
    string? Actor,
    DateTimeOffset TimestampUtc);
