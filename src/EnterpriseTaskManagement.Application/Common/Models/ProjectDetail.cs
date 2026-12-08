using EnterpriseTaskManagement.Domain.Entities.Projects;

namespace EnterpriseTaskManagement.Application.Common.Models;

/// <summary>
/// Read model for the project detail view: the summary plus the task figures
/// derived from the project's real task data. A project with no tasks reports
/// all-zero counts rather than invented progress.
/// </summary>
public sealed record ProjectDetail(
    Guid PublicId,
    string Name,
    string Code,
    string? Description,
    Guid DepartmentId,
    Guid ManagerId,
    string Status,
    DateTimeOffset StartDateUtc,
    DateTimeOffset? TargetEndDateUtc,
    int TotalTasks,
    int CompletedTasks,
    int PendingTasks,
    int OverdueTasks,
    int AssignedUserCount)
{
    public static ProjectDetail FromProject(Project project, ProjectTaskCounts counts)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(counts);
        return new ProjectDetail(
            project.PublicId,
            project.Name,
            project.Code,
            project.Description,
            project.DepartmentId,
            project.ManagerId,
            project.Status.ToString(),
            project.StartDateUtc,
            project.TargetEndDateUtc,
            counts.Total,
            counts.Completed,
            counts.Pending,
            counts.Overdue,
            counts.AssignedUserCount);
    }
}
