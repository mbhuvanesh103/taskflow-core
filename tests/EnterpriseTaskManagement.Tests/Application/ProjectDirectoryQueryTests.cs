using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.GetAllProjects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.GetProjectByPublicId;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Exercises the server-side directory filters on <see cref="GetAllProjectsQuery"/>
/// and the detail query <see cref="GetProjectByPublicIdQuery"/>. Search matches
/// name, code and description and combines with the status, department and
/// manager filters; counts always distinguish the filtered result set from the
/// unfiltered total. The detail view derives every task figure from real task
/// data — a project with no tasks reports zeros, never invented progress.
/// </summary>
public sealed class ProjectDirectoryQueryTests
{
    private static readonly Guid DepartmentId = Guid.NewGuid();

    private static int _projectCounter;

    private static Project CreateProject(
        ProjectStatus status = ProjectStatus.Planned,
        Guid? departmentId = null,
        Guid? managerId = null,
        string? name = null) =>
        Project.Create(
            name ?? "Apollo",
            $"APL-{++_projectCounter:D4}",
            departmentId ?? DepartmentId,
            managerId ?? Guid.NewGuid(),
            status: status);

    private static TaskItem CreateTask(
        Guid projectId,
        TaskItemStatus status,
        Guid? assignee = null,
        DateTimeOffset? dueDateUtc = null) =>
        TaskItem.Rehydrate(
            default,
            Guid.NewGuid(),
            $"Task {Guid.NewGuid():N}"[..20],
            null,
            projectId,
            assignee,
            TaskPriority.Medium,
            status,
            dueDateUtc,
            null);

    private static GetAllProjectsQueryHandler CreateListHandler(params Project[] projects) =>
        new(new FakeProjectRepository(projects));

    private static GetProjectByPublicIdQueryHandler CreateDetailHandler(
        Project project,
        params TaskItem[] tasks) =>
        new(
            new FakeProjectRepository([project]),
            new FakeTaskRepository(tasks));

    [Fact]
    public async Task Handle_SearchMatchesNameCodeAndDescription()
    {
        var apollo = CreateProject(name: "Launchpad Apollo");
        var portal = Project.Create(
            "Customer portal",
            "PORTAL-X",
            DepartmentId,
            Guid.NewGuid(),
            "Website refresh");
        var other = CreateProject(name: "ERP migration");
        GetAllProjectsQueryHandler handler = CreateListHandler(apollo, portal, other);

        var byName = await handler.Handle(
            new GetAllProjectsQuery(Search: "launchpad"),
            CancellationToken.None);
        var byCode = await handler.Handle(
            new GetAllProjectsQuery(Search: "portal-x"),
            CancellationToken.None);
        var byDescription = await handler.Handle(
            new GetAllProjectsQuery(Search: "website refresh"),
            CancellationToken.None);

        Assert.Equal(apollo.PublicId, Assert.Single(byName.Projects).PublicId);
        Assert.Equal(portal.PublicId, Assert.Single(byCode.Projects).PublicId);
        Assert.Equal(portal.PublicId, Assert.Single(byDescription.Projects).PublicId);
    }

    [Fact]
    public async Task Handle_FiltersByStatusAndCombinesWithSearch()
    {
        var planned = CreateProject(ProjectStatus.Planned, name: "Alpha");
        var active = CreateProject(ProjectStatus.Active, name: "Beta");
        var completed = CreateProject(ProjectStatus.Completed, name: "Gamma");
        GetAllProjectsQueryHandler handler = CreateListHandler(planned, active, completed);

        var activeOnly = await handler.Handle(
            new GetAllProjectsQuery(Status: ProjectStatus.Active),
            CancellationToken.None);
        var combined = await handler.Handle(
            new GetAllProjectsQuery(Search: "beta", Status: ProjectStatus.Active),
            CancellationToken.None);
        var conflicting = await handler.Handle(
            new GetAllProjectsQuery(Search: "beta", Status: ProjectStatus.Planned),
            CancellationToken.None);

        Assert.Equal(active.PublicId, Assert.Single(activeOnly.Projects).PublicId);
        Assert.Equal(active.PublicId, Assert.Single(combined.Projects).PublicId);
        Assert.Empty(conflicting.Projects);
    }

    [Fact]
    public async Task Handle_FiltersByDepartmentAndManager()
    {
        Guid managerB = Guid.NewGuid();
        var mine = CreateProject(managerId: managerB);
        var other = CreateProject();
        GetAllProjectsQueryHandler handler = CreateListHandler(mine, other);

        var byDepartment = await handler.Handle(
            new GetAllProjectsQuery(DepartmentId: Guid.NewGuid()),
            CancellationToken.None);
        var byManager = await handler.Handle(
            new GetAllProjectsQuery(ManagerId: managerB),
            CancellationToken.None);

        Assert.Empty(byDepartment.Projects);
        Assert.Equal(mine.PublicId, Assert.Single(byManager.Projects).PublicId);
    }

    [Fact]
    public async Task Handle_ReportsFilteredCountAndUnfilteredTotal()
    {
        var planned = CreateProject(ProjectStatus.Planned, name: "Alpha");
        var active = CreateProject(ProjectStatus.Active, name: "Beta");
        GetAllProjectsQueryHandler handler = CreateListHandler(planned, active);

        var response = await handler.Handle(
            new GetAllProjectsQuery(Status: ProjectStatus.Active),
            CancellationToken.None);

        Assert.Equal(2, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(active.PublicId, Assert.Single(response.Projects).PublicId);
    }

    [Fact]
    public async Task Handle_ExcludesSoftDeletedProjectsFromResultsAndTotals()
    {
        var kept = CreateProject();
        Project deleted = CreateProject();
        deleted.Delete("admin@example.com");
        GetAllProjectsQueryHandler handler = CreateListHandler(kept, deleted);

        var response = await handler.Handle(new GetAllProjectsQuery(), CancellationToken.None);

        Assert.Equal(1, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(kept.PublicId, Assert.Single(response.Projects).PublicId);
    }

    [Fact]
    public async Task Handle_NoMatchesReturnsEmptyListWithNonZeroTotal()
    {
        GetAllProjectsQueryHandler handler = CreateListHandler(CreateProject());

        var response = await handler.Handle(
            new GetAllProjectsQuery(Search: "nothing"),
            CancellationToken.None);

        Assert.Empty(response.Projects);
        Assert.Equal(0, response.Count);
        Assert.Equal(1, response.TotalCount);
    }

    [Fact]
    public async Task Handle_DetailReturnsRealTaskFigures()
    {
        Guid assignee = Guid.NewGuid();
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var project = CreateProject();
        TaskItem completed = CreateTask(project.PublicId, TaskItemStatus.Completed, assignee);
        TaskItem open = CreateTask(project.PublicId, TaskItemStatus.InProgress, assignee);
        TaskItem overdue = CreateTask(
            project.PublicId,
            TaskItemStatus.Blocked,
            Guid.NewGuid(),
            now.AddHours(-2));
        TaskItem upcoming = CreateTask(
            project.PublicId,
            TaskItemStatus.Todo,
            null,
            now.AddHours(48));
        GetProjectByPublicIdQueryHandler handler = CreateDetailHandler(
            project,
            completed,
            open,
            overdue,
            upcoming);

        var detail = await handler.Handle(
            new GetProjectByPublicIdQuery(project.PublicId.ToString()),
            CancellationToken.None);

        Assert.Equal(project.PublicId, detail.PublicId);
        Assert.Equal("Planned", detail.Status);
        Assert.Equal(4, detail.TotalTasks);
        Assert.Equal(1, detail.CompletedTasks);
        Assert.Equal(3, detail.PendingTasks);
        Assert.Equal(1, detail.OverdueTasks);
        Assert.Equal(2, detail.AssignedUserCount);
    }

    [Fact]
    public async Task Handle_DetailReportsZerosForProjectWithoutTasks()
    {
        var project = CreateProject();
        GetProjectByPublicIdQueryHandler handler = CreateDetailHandler(project);

        var detail = await handler.Handle(
            new GetProjectByPublicIdQuery(project.PublicId.ToString()),
            CancellationToken.None);

        Assert.Equal(0, detail.TotalTasks);
        Assert.Equal(0, detail.CompletedTasks);
        Assert.Equal(0, detail.PendingTasks);
        Assert.Equal(0, detail.OverdueTasks);
        Assert.Equal(0, detail.AssignedUserCount);
    }

    [Fact]
    public async Task Handle_DetailCountsIgnoreDeletedTasks()
    {
        var project = CreateProject();
        TaskItem kept = CreateTask(project.PublicId, TaskItemStatus.Todo);
        TaskItem deleted = CreateTask(project.PublicId, TaskItemStatus.Completed, Guid.NewGuid());
        deleted.Delete("admin@example.com");
        GetProjectByPublicIdQueryHandler handler = CreateDetailHandler(project, kept, deleted);

        var detail = await handler.Handle(
            new GetProjectByPublicIdQuery(project.PublicId.ToString()),
            CancellationToken.None);

        Assert.Equal(1, detail.TotalTasks);
        Assert.Equal(0, detail.CompletedTasks);
        Assert.Equal(1, detail.PendingTasks);
    }

    [Fact]
    public async Task Handle_DetailRejectsUnknownOrMalformedPublicId()
    {
        GetProjectByPublicIdQueryHandler handler = CreateDetailHandler(CreateProject());

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new GetProjectByPublicIdQuery(Guid.NewGuid().ToString()),
            CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new GetProjectByPublicIdQuery("not-a-guid"),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_DetailRejectsSoftDeletedProject()
    {
        Project deleted = CreateProject();
        deleted.Delete("admin@example.com");
        GetProjectByPublicIdQueryHandler handler = CreateDetailHandler(deleted);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new GetProjectByPublicIdQuery(deleted.PublicId.ToString()),
            CancellationToken.None));
    }
}
