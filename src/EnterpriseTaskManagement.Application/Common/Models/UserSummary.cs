using EnterpriseTaskManagement.Domain.Entities.Users;

namespace EnterpriseTaskManagement.Application.Common.Models;

/// <summary>
/// Read model shared by the user queries. A DTO: it exposes primitives only, so
/// Domain value objects never cross the API boundary. <see cref="Role"/> lets the
/// UI explain who is being removed without guessing from other fields, while
/// <see cref="DepartmentName"/> and <see cref="CreatedAtUtc"/> support the
/// read-only profile view. The password hash is never part of this contract.
/// </summary>
public sealed record UserSummary(
    Guid PublicId,
    string FullName,
    string Email,
    string EmployeeCode,
    Guid DepartmentId,
    string? DepartmentName,
    string Role,
    bool IsActive,
    DateTimeOffset? CreatedAtUtc)
{
    /// <summary>
    /// Projects a <see cref="User"/> aggregate onto the read model. The
    /// department name is resolved by the query handler in a single lookup so no
    /// caller has to issue a query per user.
    /// </summary>
    public static UserSummary FromUser(User user, string? departmentName = null)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new UserSummary(
            user.PublicId,
            user.Name.Full,
            user.Email.Value,
            user.EmployeeCode.Value,
            user.DepartmentId,
            departmentName,
            user.Role.ToString(),
            user.IsActive,
            user.CreatedAtUtc == default ? null : user.CreatedAtUtc);
    }
}
