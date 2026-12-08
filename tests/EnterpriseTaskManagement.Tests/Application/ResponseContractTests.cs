using System.Text.Json;

using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetProjectDashboard;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetTaskDashboard;
using EnterpriseTaskManagement.Application.Features.Departments.Queries.GetAllDepartments;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.GetAllProjects;
using EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetAllTasks;
using EnterpriseTaskManagement.Application.Features.Users.Queries.GetAllUsers;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

namespace EnterpriseTaskManagement.Tests.Application;

public sealed class ResponseContractTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public void UserSummary_ProjectsPrimitivesOnly()
    {
        Guid publicId = Guid.NewGuid();
        Guid departmentId = Guid.NewGuid();

        User user = User.Rehydrate(
            Guid.NewGuid(),
            publicId,
            FullName.Create("Ada", "Lovelace"),
            Email.Create("ada@example.com"),
            EmployeeCode.Create("EMP000123"),
            departmentId,
            isActive: true);

        UserSummary summary = UserSummary.FromUser(user);

        Assert.Equal(publicId, summary.PublicId);
        Assert.Equal("Ada Lovelace", summary.FullName);
        Assert.Equal("ada@example.com", summary.Email);
        Assert.Equal("EMP000123", summary.EmployeeCode);
        Assert.True(summary.IsActive);
        Assert.Equal("Employee", summary.Role);
    }

    [Fact]
    public void DepartmentSummary_ProjectsPrimitivesOnly()
    {
        Guid publicId = Guid.NewGuid();
        Department department = Department.Rehydrate(
            Guid.NewGuid(),
            publicId,
            "Engineering",
            "ENG",
            "Builds things",
            isActive: true);

        DepartmentSummary summary = DepartmentSummary.FromDepartment(department);

        Assert.Equal(publicId, summary.PublicId);
        Assert.Equal("Engineering", summary.Name);
        Assert.Equal("ENG", summary.Code);
        Assert.Equal("Builds things", summary.Description);
        Assert.True(summary.IsActive);
    }

    [Fact]
    public void GetAllUsersResponse_SerializesToUsersAndCount()
    {
        Guid departmentId = Guid.NewGuid();
        var response = new GetAllUsersResponse(
            new[]
            {
                new UserSummary(
                    Guid.NewGuid(),
                    "Ada Lovelace",
                    "ada@example.com",
                    "EMP000123",
                    departmentId,
                    "Engineering",
                    "Employee",
                    IsActive: true,
                    CreatedAtUtc: DateTimeOffset.UtcNow),
            },
            Count: 1,
            TotalCount: 7);

        string json = JsonSerializer.Serialize(response, WebJson);

        Assert.Contains("\"users\"", json, StringComparison.Ordinal);
        Assert.Contains("\"count\":1", json, StringComparison.Ordinal);
        Assert.Contains("\"totalCount\":7", json, StringComparison.Ordinal);
        Assert.Contains($"\"departmentId\":\"{departmentId}\"", json, StringComparison.Ordinal);
        Assert.Contains("\"departmentName\":\"Engineering\"", json, StringComparison.Ordinal);
        Assert.Contains("\"role\":\"Employee\"", json, StringComparison.Ordinal);
        Assert.Contains("\"createdAtUtc\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"passwordHash\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Users\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void GetAllDepartmentsResponse_SerializesToDepartmentsAndCount()
    {
        var response = new GetAllDepartmentsResponse(
            new[] { new DepartmentSummary(Guid.NewGuid(), "Engineering", "ENG", null, true) },
            1,
            7);

        string json = JsonSerializer.Serialize(response, WebJson);

        Assert.Contains("\"departments\"", json, StringComparison.Ordinal);
        Assert.Contains("\"count\"", json, StringComparison.Ordinal);
        Assert.Contains("\"totalCount\":7", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Departments\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectSummary_ProjectsPrimitivesOnly()
    {
        Guid departmentId = Guid.NewGuid();
        Guid managerId = Guid.NewGuid();
        Project project = Project.Create(
            "Apollo",
            "APOLLO",
            departmentId,
            managerId,
            status: ProjectStatus.Active);

        ProjectSummary summary = ProjectSummary.FromProject(project);

        Assert.Equal(project.PublicId, summary.PublicId);
        Assert.Equal("Apollo", summary.Name);
        Assert.Equal("APOLLO", summary.Code);
        Assert.Equal(departmentId, summary.DepartmentId);
        Assert.Equal(managerId, summary.ManagerId);
        Assert.Equal("Active", summary.Status);
    }

    [Fact]
    public void TaskSummary_ProjectsPrimitivesOnly()
    {
        Guid projectId = Guid.NewGuid();
        Guid assigneeId = Guid.NewGuid();
        TaskItem task = TaskItem.Create(
            "Write the runbook",
            projectId,
            assignedUserId: assigneeId,
            priority: TaskPriority.High);

        TaskSummary summary = TaskSummary.FromTask(task);

        Assert.Equal(task.PublicId, summary.PublicId);
        Assert.Equal("Write the runbook", summary.Title);
        Assert.Equal(projectId, summary.ProjectId);
        Assert.Equal(assigneeId, summary.AssignedUserId);
        Assert.Equal("High", summary.Priority);
        Assert.Equal("Todo", summary.Status);
        Assert.Null(summary.CompletedAtUtc);
    }

    [Fact]
    public void GetAllProjectsResponse_SerializesToProjectsAndCount()
    {
        var response = new GetAllProjectsResponse(
            new[]
            {
                new ProjectSummary(
                    Guid.NewGuid(),
                    "Apollo",
                    "APOLLO",
                    null,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Active",
                    DateTimeOffset.UtcNow,
                    null),
            },
            1,
            7);

        string json = JsonSerializer.Serialize(response, WebJson);

        Assert.Contains("\"projects\"", json, StringComparison.Ordinal);
        Assert.Contains("\"count\"", json, StringComparison.Ordinal);
        Assert.Contains("\"totalCount\":7", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Projects\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void GetAllTasksResponse_SerializesToTasksAndCount()
    {
        var response = new GetAllTasksResponse(
            new[]
            {
                new TaskSummary(
                    Guid.NewGuid(),
                    "Write the runbook",
                    null,
                    Guid.NewGuid(),
                    null,
                    "Medium",
                    "Todo",
                    null,
                    null),
            },
            1,
            9);

        string json = JsonSerializer.Serialize(response, WebJson);

        Assert.Contains("\"tasks\"", json, StringComparison.Ordinal);
        Assert.Contains("\"count\"", json, StringComparison.Ordinal);
        Assert.Contains("\"totalCount\":9", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Tasks\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void DashboardSummaryResponse_KeepsUnentitledSectionsNull()
    {
        var summary = new DashboardSummary(
            TotalUsers: null,
            ActiveUsers: null,
            TotalDepartments: null,
            ActiveDepartments: null,
            TotalProjects: null,
            ActiveProjects: null,
            TotalTasks: 0,
            CompletedTasks: 0,
            PendingTasks: 0,
            OverdueTasks: 0,
            DueTodayTasks: 0);

        var response = new GetDashboardSummaryResponse(
            summary,
            "AssignedTasks",
            DateTimeOffset.UtcNow);

        string json = JsonSerializer.Serialize(response, WebJson);

        Assert.Contains("\"summary\"", json, StringComparison.Ordinal);
        Assert.Contains("\"scope\":\"AssignedTasks\"", json, StringComparison.Ordinal);
        Assert.Contains("\"totalUsers\":null", json, StringComparison.Ordinal);
        Assert.Contains("\"activeUsers\":null", json, StringComparison.Ordinal);
        Assert.Contains("\"totalDepartments\":null", json, StringComparison.Ordinal);
        Assert.Contains("\"activeDepartments\":null", json, StringComparison.Ordinal);
        Assert.Contains("\"totalProjects\":null", json, StringComparison.Ordinal);
        Assert.Contains("\"activeProjects\":null", json, StringComparison.Ordinal);
        Assert.Contains("\"totalTasks\":0", json, StringComparison.Ordinal);
        Assert.Contains("\"pendingTasks\":0", json, StringComparison.Ordinal);
        Assert.Contains("\"generatedAtUtc\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void TaskDashboardResponse_SerializesInsightListsAndWithheldWorkload()
    {
        Guid projectId = Guid.NewGuid();
        var activity = new DashboardTaskActivity(
            Guid.NewGuid(),
            "Ship the release",
            projectId,
            "Apollo",
            "High",
            "Todo",
            DateTimeOffset.UtcNow.AddDays(-1),
            null,
            DateTimeOffset.UtcNow.AddDays(-3));

        var metrics = new DashboardTaskMetrics(
            Total: 1,
            Completed: 0,
            Pending: 1,
            Overdue: 1,
            DueToday: 0,
            Unassigned: 0,
            ByStatus: [new DashboardCount("Todo", 1)],
            ByPriority: [new DashboardCount("High", 1)],
            RecentlyCreated: [activity],
            RecentlyCompleted: [],
            OverdueTasks: [activity],
            Workload: null);

        var response = new GetTaskDashboardResponse(
            metrics,
            "AssignedTasks",
            DateTimeOffset.UtcNow);

        string json = JsonSerializer.Serialize(response, WebJson);

        Assert.Contains("\"tasks\"", json, StringComparison.Ordinal);
        Assert.Contains("\"recentlyCreated\"", json, StringComparison.Ordinal);
        Assert.Contains("\"recentlyCompleted\"", json, StringComparison.Ordinal);
        Assert.Contains("\"overdueTasks\"", json, StringComparison.Ordinal);
        Assert.Contains("\"workload\":null", json, StringComparison.Ordinal);
        Assert.Contains("\"projectName\":\"Apollo\"", json, StringComparison.Ordinal);
        Assert.Contains("\"scope\":\"AssignedTasks\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectDashboardResponse_SerializesDerivedCompletion()
    {
        var insight = new DashboardProjectInsight(
            Guid.NewGuid(),
            "Apollo",
            "APOLLO",
            "Active",
            DateTimeOffset.UtcNow.AddDays(-1),
            TotalTasks: 3,
            CompletedTasks: 1,
            OverdueTasks: 1,
            CompletionPercent: 33);

        var metrics = new DashboardProjectMetrics(
            Total: 1,
            Active: 1,
            TaskTotal: 3,
            TaskCompleted: 1,
            ByStatus: [new DashboardCount("Active", 1)],
            Recent: [insight]);

        var response = new GetProjectDashboardResponse(
            metrics,
            "ManagedProjects",
            DateTimeOffset.UtcNow);

        string json = JsonSerializer.Serialize(response, WebJson);

        Assert.Contains("\"projects\"", json, StringComparison.Ordinal);
        Assert.Contains("\"taskTotal\":3", json, StringComparison.Ordinal);
        Assert.Contains("\"taskCompleted\":1", json, StringComparison.Ordinal);
        Assert.Contains("\"completionPercent\":33", json, StringComparison.Ordinal);
        Assert.Contains("\"lastActivityAtUtc\"", json, StringComparison.Ordinal);
        Assert.Contains("\"scope\":\"ManagedProjects\"", json, StringComparison.Ordinal);
    }
}
