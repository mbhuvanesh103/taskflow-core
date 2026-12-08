using EnterpriseTaskManagement.Domain.Entities.Departments;

namespace EnterpriseTaskManagement.Application.Common.Models;

/// <summary>
/// Read model for the department detail view. Flattens the summary plus the
/// aggregate figures the UI uses: active members assigned to the department and
/// the number of non-deleted projects it owns.
/// </summary>
public sealed record DepartmentDetail(
    Guid PublicId,
    string Name,
    string Code,
    string? Description,
    bool IsActive,
    int ActiveEmployeeCount,
    int ProjectCount)
{
    public static DepartmentDetail FromDepartment(
        Department department,
        int activeEmployeeCount,
        int projectCount)
    {
        ArgumentNullException.ThrowIfNull(department);
        return new DepartmentDetail(
            department.PublicId,
            department.Name,
            department.Code,
            department.Description,
            department.IsActive,
            activeEmployeeCount,
            projectCount);
    }
}
