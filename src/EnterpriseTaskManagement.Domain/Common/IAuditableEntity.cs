namespace EnterpriseTaskManagement.Domain.Common;

/// <summary>
/// Non-generic view of an auditable entity. Persistence can stamp every
/// aggregate regardless of its identifier type (Guid for Users/Departments,
/// long for Projects/Tasks) without reflecting over the generic base type.
/// </summary>
public interface IAuditableEntity
{
    bool IsDeleted { get; }

    void MarkCreated(DateTimeOffset whenUtc, string? by = null);

    void MarkModified(DateTimeOffset whenUtc, string? by = null);

    void MarkDeleted(DateTimeOffset whenUtc, string? by = null);
}
