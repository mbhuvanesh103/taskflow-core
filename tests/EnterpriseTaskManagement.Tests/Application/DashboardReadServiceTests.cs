using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;
using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Pins the dashboard scoping rules and the exact counters produced from the
/// visible rows. Sections a role is not entitled to stay null; they are never
/// reported as zero. Soft-deleted rows never contribute.
/// </summary>
public sealed class DashboardReadServiceTests
{
    private static readonly Guid OtherManagerId = Guid.NewGuid();

    private static (DashboardReadService Service, CallerContext Admin, CallerContext Manager, CallerContext Employee)
        CreateFixture()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;

        Department engineering = Department.Create("Engineering", "ENG");
        Department operations = Department.Create("Operations", "OPS", isActive: false);

        User admin = NewUser(1, "Ada", "Admin", UserRole.Admin, engineering.PublicId);
        User manager = NewUser(2, "Mia", "Manager", UserRole.Manager, engineering.PublicId);
        User employee = NewUser(3, "Eli", "Employee", UserRole.Employee, engineering.PublicId);
        User inactive = NewUser(4, "Ian", "Inactive", UserRole.Employee, operations.PublicId, isActive: false);

        Project led = Project.Create(
            "Apollo",
            "APOLLO",
            engineering.PublicId,
            manager.PublicId,
            status: ProjectStatus.Active);
        led.MarkCreated(now.AddDays(-10), "tester");
        led.MarkModified(now.AddDays(-1), "tester");

        Project other = Project.Create(
            "Zeus",
            "ZEUS",
            engineering.PublicId,
            OtherManagerId,
            status: ProjectStatus.Planned);
        other.MarkCreated(now.AddDays(-8), "tester");

        Project deletedProject = Project.Create(
            "Hades",
            "HADES",
            engineering.PublicId,
            manager.PublicId,
            status: ProjectStatus.Active);
        deletedProject.MarkCreated(now.AddDays(-9), "tester");
        deletedProject.Delete("tester");

        DateTimeOffset tomorrow = now.AddDays(1);
        // End of the current UTC day, so a "due today" task is always still in
        // the future and cannot also be counted as overdue.
        DateTimeOffset today = new(
            now.UtcDateTime.Date.AddDays(1).AddTicks(-1),
            TimeSpan.Zero);

        TaskItem overdue = NewTask(
            "Overdue todo", led.PublicId, employee.PublicId, TaskPriority.High, TaskItemStatus.Todo,
            now.AddDays(-1), createdAtUtc: now.AddDays(-5));
        TaskItem dueToday = NewTask(
            "Due today", led.PublicId, manager.PublicId, TaskPriority.Critical, TaskItemStatus.InProgress,
            today, createdAtUtc: now.AddDays(-4));
        TaskItem unassigned = NewTask(
            "Unassigned", led.PublicId, null, TaskPriority.Low, TaskItemStatus.Todo, tomorrow,
            createdAtUtc: now.AddDays(-3));
        TaskItem completedElsewhere = NewTask(
            "Completed", other.PublicId, employee.PublicId, TaskPriority.Medium, TaskItemStatus.Completed,
            null, createdAtUtc: now.AddDays(-2), completedAtUtc: now.AddDays(-1));
        TaskItem deletedTask = NewTask(
            "Deleted", led.PublicId, employee.PublicId, TaskPriority.High, TaskItemStatus.Todo,
            now.AddDays(-2), createdAtUtc: now.AddDays(-10));
        deletedTask.Delete("tester");

        var service = new DashboardReadService(
            new FakeProjectRepository([led, other, deletedProject]),
            new FakeTaskRepository([overdue, dueToday, unassigned, completedElsewhere, deletedTask]),
            new FakeUserRepository([admin, manager, employee, inactive]),
            new FakeDepartmentRepository([engineering, operations]));

        return (
            service,
            new CallerContext(admin.PublicId, UserRole.Admin),
            new CallerContext(manager.PublicId, UserRole.Manager),
            new CallerContext(employee.PublicId, UserRole.Employee));
    }

    private static User NewUser(
        int number,
        string first,
        string last,
        UserRole role,
        Guid departmentId,
        bool isActive = true) =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create(first, last),
            Email.Create($"{first}.{last}@example.com".ToLowerInvariant()),
            EmployeeCode.Create($"EMP{number:D6}"),
            departmentId,
            isActive,
            role);

    private static TaskItem NewTask(
        string title,
        Guid projectId,
        Guid? assignee,
        TaskPriority priority,
        TaskItemStatus status,
        DateTimeOffset? dueDateUtc,
        DateTimeOffset? createdAtUtc = null,
        DateTimeOffset? completedAtUtc = null)
    {
        TaskItem task = TaskItem.Rehydrate(
            id: 0,
            publicId: Guid.NewGuid(),
            title: title,
            description: null,
            projectId: projectId,
            assignedUserId: assignee,
            priority: priority,
            status: status,
            dueDateUtc: dueDateUtc,
            completedAtUtc: completedAtUtc
                ?? (status == TaskItemStatus.Completed ? DateTimeOffset.UtcNow : null));

        if (createdAtUtc is { } created)
        {
            task.MarkCreated(created, "tester");
        }

        return task;
    }

    [Fact]
    public async Task EmployeeSummary_HidesPeopleAndProjectsAndScopesTasksToAssignments()
    {
        var (service, _, _, employee) = CreateFixture();

        DashboardSummary summary = await service.GetSummaryAsync(employee, default);

        Assert.Null(summary.TotalUsers);
        Assert.Null(summary.ActiveUsers);
        Assert.Null(summary.TotalDepartments);
        Assert.Null(summary.ActiveDepartments);
        Assert.Null(summary.TotalProjects);
        Assert.Null(summary.ActiveProjects);
        Assert.Equal(2, summary.TotalTasks);
        Assert.Equal(1, summary.CompletedTasks);
        Assert.Equal(1, summary.PendingTasks);
        Assert.Equal(1, summary.OverdueTasks);
        Assert.Equal(0, summary.DueTodayTasks);
    }

    [Fact]
    public async Task ManagerSummary_HidesPeopleAndScopesProjectsAndTasksToLedProjects()
    {
        var (service, _, manager, _) = CreateFixture();

        DashboardSummary summary = await service.GetSummaryAsync(manager, default);

        Assert.Null(summary.TotalUsers);
        Assert.Null(summary.ActiveUsers);
        Assert.Null(summary.TotalDepartments);
        Assert.Null(summary.ActiveDepartments);
        Assert.Equal(1, summary.TotalProjects);
        Assert.Equal(1, summary.ActiveProjects);
        Assert.Equal(3, summary.TotalTasks);
        Assert.Equal(0, summary.CompletedTasks);
        Assert.Equal(3, summary.PendingTasks);
        Assert.Equal(1, summary.OverdueTasks);
        Assert.Equal(1, summary.DueTodayTasks);
    }

    [Fact]
    public async Task AdminSummary_IncludesOrganizationWideSections()
    {
        var (service, admin, _, _) = CreateFixture();

        DashboardSummary summary = await service.GetSummaryAsync(admin, default);

        Assert.Equal(4, summary.TotalUsers);
        Assert.Equal(3, summary.ActiveUsers);
        Assert.Equal(2, summary.TotalDepartments);
        Assert.Equal(1, summary.ActiveDepartments);
        Assert.Equal(2, summary.TotalProjects);
        Assert.Equal(1, summary.ActiveProjects);
        Assert.Equal(4, summary.TotalTasks);
        Assert.Equal(1, summary.CompletedTasks);
        Assert.Equal(3, summary.PendingTasks);
        Assert.Equal(1, summary.OverdueTasks);
        Assert.Equal(1, summary.DueTodayTasks);
    }

    [Fact]
    public async Task TaskMetrics_GroupsByEveryDomainStatusAndPriority()
    {
        var (service, admin, _, _) = CreateFixture();

        DashboardTaskMetrics metrics = await service.GetTaskMetricsAsync(admin, default);

        Assert.Equal(4, metrics.Total);
        Assert.Equal(1, metrics.Completed);
        Assert.Equal(3, metrics.Pending);
        Assert.Equal(1, metrics.Overdue);
        Assert.Equal(1, metrics.DueToday);
        Assert.Equal(1, metrics.Unassigned);

        Assert.Equal(5, metrics.ByStatus.Count);
        Assert.Equal(2, CountFor(metrics.ByStatus, nameof(TaskItemStatus.Todo)));
        Assert.Equal(1, CountFor(metrics.ByStatus, nameof(TaskItemStatus.InProgress)));
        Assert.Equal(0, CountFor(metrics.ByStatus, nameof(TaskItemStatus.Review)));
        Assert.Equal(1, CountFor(metrics.ByStatus, nameof(TaskItemStatus.Completed)));
        Assert.Equal(0, CountFor(metrics.ByStatus, nameof(TaskItemStatus.Blocked)));

        Assert.Equal(4, metrics.ByPriority.Count);
        Assert.Equal(1, CountFor(metrics.ByPriority, nameof(TaskPriority.Low)));
        Assert.Equal(1, CountFor(metrics.ByPriority, nameof(TaskPriority.Medium)));
        Assert.Equal(1, CountFor(metrics.ByPriority, nameof(TaskPriority.High)));
        Assert.Equal(1, CountFor(metrics.ByPriority, nameof(TaskPriority.Critical)));
    }

    [Fact]
    public async Task TaskMetrics_ExposesRecentActivityAndOverdueItems()
    {
        var (service, admin, _, _) = CreateFixture();

        DashboardTaskMetrics metrics = await service.GetTaskMetricsAsync(admin, default);

        Assert.Equal(4, metrics.RecentlyCreated.Count);
        Assert.Equal("Completed", metrics.RecentlyCreated[0].Status);
        Assert.Equal("Unassigned", metrics.RecentlyCreated[1].Title);
        Assert.All(metrics.RecentlyCreated, item => Assert.NotNull(item.ProjectName));

        DashboardTaskActivity completed = Assert.Single(metrics.RecentlyCompleted);
        Assert.Equal("Completed", completed.Status);
        Assert.NotNull(completed.CompletedAtUtc);

        DashboardTaskActivity overdue = Assert.Single(metrics.OverdueTasks);
        Assert.Equal("Overdue todo", overdue.Title);
        Assert.Equal("High", overdue.Priority);
    }

    [Fact]
    public async Task TaskMetrics_WorkloadIsScopedAndOrderedByActiveTasks()
    {
        var (service, admin, _, _) = CreateFixture();

        DashboardTaskMetrics metrics = await service.GetTaskMetricsAsync(admin, default);

        Assert.NotNull(metrics.Workload);
        Assert.Equal(2, metrics.Workload!.Count);

        // Eli has one active overdue task and one completed task; Mia has one
        // active task that is not overdue, so Eli sorts first.
        Assert.Equal("Eli Employee", metrics.Workload[0].UserName);
        Assert.Equal(1, metrics.Workload[0].ActiveTasks);
        Assert.Equal(1, metrics.Workload[0].OverdueTasks);
        Assert.Equal(1, metrics.Workload[0].CompletedTasks);

        Assert.Equal("Mia Manager", metrics.Workload[1].UserName);
        Assert.Equal(1, metrics.Workload[1].ActiveTasks);
        Assert.Equal(0, metrics.Workload[1].OverdueTasks);
    }

    [Fact]
    public async Task TaskMetrics_ManagerWorkloadOnlyIncludesLedProjects()
    {
        var (service, _, manager, _) = CreateFixture();

        DashboardTaskMetrics metrics = await service.GetTaskMetricsAsync(manager, default);

        Assert.NotNull(metrics.Workload);
        Assert.Equal(2, metrics.Workload!.Count);

        // The completed task lives in a project this manager does not lead, so
        // Eli's completed count stays 0 even though it is 1 for the Admin.
        DashboardWorkloadItem eli = metrics.Workload.Single(item => item.UserName == "Eli Employee");
        Assert.Equal(1, eli.ActiveTasks);
        Assert.Equal(1, eli.OverdueTasks);
        Assert.Equal(0, eli.CompletedTasks);
    }

    [Fact]
    public async Task TaskMetrics_WorkloadIsNullForAnEmployee()
    {
        var (service, _, _, employee) = CreateFixture();

        DashboardTaskMetrics metrics = await service.GetTaskMetricsAsync(employee, default);

        Assert.Null(metrics.Workload);
        Assert.Equal(2, metrics.Total);
        Assert.Equal(1, metrics.Completed);
        Assert.Equal(1, metrics.Pending);
    }

    [Fact]
    public async Task TaskMetrics_RecentLists_AreOrderedAndLimited()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        Department engineering = Department.Create("Engineering", "ENG");
        User admin = NewUser(1, "Ada", "Admin", UserRole.Admin, engineering.PublicId);
        Project project = Project.Create(
            "Apollo",
            "APOLLO",
            engineering.PublicId,
            admin.PublicId,
            status: ProjectStatus.Active);

        List<TaskItem> tasks = Enumerable.Range(1, 7)
            .Select(index => NewTask(
                $"Task {index}",
                project.PublicId,
                admin.PublicId,
                TaskPriority.Medium,
                index <= 2 ? TaskItemStatus.Completed : TaskItemStatus.Todo,
                dueDateUtc: null,
                createdAtUtc: now.AddHours(-index),
                completedAtUtc: index <= 2 ? now.AddMinutes(-index) : null))
            .ToList();

        var service = new DashboardReadService(
            new FakeProjectRepository([project]),
            new FakeTaskRepository(tasks),
            new FakeUserRepository([admin]),
            new FakeDepartmentRepository([engineering]));

        DashboardTaskMetrics metrics = await service.GetTaskMetricsAsync(
            new CallerContext(admin.PublicId, UserRole.Admin),
            default);

        Assert.Equal(5, metrics.RecentlyCreated.Count);
        Assert.Equal("Task 1", metrics.RecentlyCreated[0].Title);
        Assert.Equal("Task 5", metrics.RecentlyCreated[4].Title);
        Assert.Equal(2, metrics.RecentlyCompleted.Count);
        Assert.Equal("Task 1", metrics.RecentlyCompleted[0].Title);
        Assert.Equal("Task 2", metrics.RecentlyCompleted[1].Title);
    }

    [Fact]
    public async Task ProjectMetrics_AreScopedToLedProjectsForAManager()
    {
        var (service, _, manager, _) = CreateFixture();

        DashboardProjectMetrics metrics = await service.GetProjectMetricsAsync(manager, default);

        Assert.Equal(1, metrics.Total);
        Assert.Equal(1, metrics.Active);
        Assert.Equal(3, metrics.TaskTotal);
        Assert.Equal(0, metrics.TaskCompleted);
        Assert.Equal(5, metrics.ByStatus.Count);
        Assert.Equal(0, CountFor(metrics.ByStatus, nameof(ProjectStatus.Planned)));
        Assert.Equal(1, CountFor(metrics.ByStatus, nameof(ProjectStatus.Active)));
        Assert.Equal(0, CountFor(metrics.ByStatus, nameof(ProjectStatus.Cancelled)));

        DashboardProjectInsight insight = Assert.Single(metrics.Recent);
        Assert.Equal("Apollo", insight.Name);
        Assert.Equal("APOLLO", insight.Code);
        Assert.Equal("Active", insight.Status);
        Assert.Equal(3, insight.TotalTasks);
        Assert.Equal(0, insight.CompletedTasks);
        Assert.Equal(1, insight.OverdueTasks);
        Assert.Equal(0, insight.CompletionPercent);
        Assert.NotNull(insight.LastActivityAtUtc);
    }

    [Fact]
    public async Task ProjectMetrics_IncludeEveryProjectForAnAdmin()
    {
        var (service, admin, _, _) = CreateFixture();

        DashboardProjectMetrics metrics = await service.GetProjectMetricsAsync(admin, default);

        Assert.Equal(2, metrics.Total);
        Assert.Equal(1, metrics.Active);
        Assert.Equal(4, metrics.TaskTotal);
        Assert.Equal(1, metrics.TaskCompleted);
        Assert.Equal(1, CountFor(metrics.ByStatus, nameof(ProjectStatus.Planned)));
        Assert.Equal(1, CountFor(metrics.ByStatus, nameof(ProjectStatus.Active)));

        Assert.Equal(2, metrics.Recent.Count);
        Assert.Equal("Apollo", metrics.Recent[0].Name);

        DashboardProjectInsight apollo = metrics.Recent.Single(item => item.Name == "Apollo");
        Assert.Equal(3, apollo.TotalTasks);
        Assert.Equal(0, apollo.CompletedTasks);
        Assert.Equal(0, apollo.CompletionPercent);

        DashboardProjectInsight zeus = metrics.Recent.Single(item => item.Name == "Zeus");
        Assert.Equal(1, zeus.TotalTasks);
        Assert.Equal(1, zeus.CompletedTasks);
        Assert.Equal(100, zeus.CompletionPercent);
    }

    [Fact]
    public async Task ProjectMetrics_CompletionPercentRoundsToTheNearestWholeNumber()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        Department engineering = Department.Create("Engineering", "ENG");
        User admin = NewUser(1, "Ada", "Admin", UserRole.Admin, engineering.PublicId);

        Project oneThird = Project.Create(
            "One third",
            "ONE-THIRD",
            engineering.PublicId,
            admin.PublicId,
            status: ProjectStatus.Active);
        Project twoThirds = Project.Create(
            "Two thirds",
            "TWO-THIRDS",
            engineering.PublicId,
            admin.PublicId,
            status: ProjectStatus.Active);

        var tasks = new List<TaskItem>
        {
            NewTask("A1", oneThird.PublicId, admin.PublicId, TaskPriority.Medium, TaskItemStatus.Completed, null, createdAtUtc: now.AddDays(-3)),
            NewTask("A2", oneThird.PublicId, admin.PublicId, TaskPriority.Medium, TaskItemStatus.Todo, null, createdAtUtc: now.AddDays(-2)),
            NewTask("A3", oneThird.PublicId, admin.PublicId, TaskPriority.Medium, TaskItemStatus.Todo, null, createdAtUtc: now.AddDays(-1)),
            NewTask("B1", twoThirds.PublicId, admin.PublicId, TaskPriority.Medium, TaskItemStatus.Completed, null, createdAtUtc: now.AddDays(-3)),
            NewTask("B2", twoThirds.PublicId, admin.PublicId, TaskPriority.Medium, TaskItemStatus.Completed, null, createdAtUtc: now.AddDays(-2)),
            NewTask("B3", twoThirds.PublicId, admin.PublicId, TaskPriority.Medium, TaskItemStatus.Todo, null, createdAtUtc: now.AddDays(-1)),
        };

        var service = new DashboardReadService(
            new FakeProjectRepository([oneThird, twoThirds]),
            new FakeTaskRepository(tasks),
            new FakeUserRepository([admin]),
            new FakeDepartmentRepository([engineering]));

        DashboardProjectMetrics metrics = await service.GetProjectMetricsAsync(
            new CallerContext(admin.PublicId, UserRole.Admin),
            default);

        Assert.Equal(33, metrics.Recent.Single(item => item.Name == "One third").CompletionPercent);
        Assert.Equal(67, metrics.Recent.Single(item => item.Name == "Two thirds").CompletionPercent);
    }

    [Fact]
    public async Task ProjectMetrics_AreForbiddenForAnEmployee()
    {
        var (service, _, _, employee) = CreateFixture();

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.GetProjectMetricsAsync(employee, default));
    }

    [Fact]
    public async Task UserMetrics_AreForbiddenForANonAdmin()
    {
        var (service, _, manager, _) = CreateFixture();

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.GetUserMetricsAsync(manager, default));
    }

    [Fact]
    public async Task UserMetrics_CountPeopleAndDepartmentsForAnAdmin()
    {
        var (service, admin, _, _) = CreateFixture();

        DashboardUserMetrics metrics = await service.GetUserMetricsAsync(admin, default);

        Assert.Equal(4, metrics.TotalUsers);
        Assert.Equal(3, metrics.ActiveUsers);
        Assert.Equal(1, metrics.InactiveUsers);
        Assert.Equal(3, metrics.ByRole.Count);
        Assert.Equal(2, CountFor(metrics.ByRole, nameof(UserRole.Employee)));
        Assert.Equal(1, CountFor(metrics.ByRole, nameof(UserRole.Manager)));
        Assert.Equal(1, CountFor(metrics.ByRole, nameof(UserRole.Admin)));
        Assert.Equal(2, metrics.TotalDepartments);
        Assert.Equal(1, metrics.ActiveDepartments);
    }

    private static int CountFor(IEnumerable<DashboardCount> counts, string key) =>
        counts.Single(count => count.Key == key).Count;
}
