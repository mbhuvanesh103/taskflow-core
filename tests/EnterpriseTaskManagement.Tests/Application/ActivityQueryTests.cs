using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Features.Activity.Queries.GetActivity;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// The activity feed is derived from the real audit stamps written by the unit
/// of work: creation, last modification, completion (tasks) and soft deletion.
/// It crosses every aggregate — including soft-deleted rows — plus it filters by
/// entity type and pages with an accurate unfiltered total.
/// </summary>
public sealed class ActivityQueryTests
{
    private const string Actor = "admin@example.com";

    private const string OtherActor = "manager@example.com";

    private static readonly CallerContext AdminCaller =
        new(Guid.NewGuid(), UserRole.Admin);

    private static int _counter;

    private static User CreateUser(string email) =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Test", "User"),
            Email.Create(email),
            EmployeeCode.Create($"EMP{_counter++:D6}"),
            Guid.Empty,
            true,
            UserRole.Employee);

    private static Project CreateProject() =>
        Project.Create($"Project {_counter}", $"PRJ-{_counter++:D4}", Guid.NewGuid(), Guid.NewGuid());

    private static TaskItem CreateTask(
        Guid projectId,
        DateTimeOffset? dueDateUtc = null,
        TaskItemStatus status = TaskItemStatus.Todo) =>
        TaskItem.Rehydrate(
            default,
            Guid.NewGuid(),
            $"Task {_counter}",
            null,
            projectId,
            Guid.NewGuid(),
            TaskPriority.Medium,
            status,
            dueDateUtc,
            status == TaskItemStatus.Completed ? DateTimeOffset.UtcNow : null);

    [Fact]
    public async Task Handle_DerivesCreatedUpdatedDeletedEntriesFromAuditStamps()
    {
        User createdUser = CreateUser("a@example.com");
        createdUser.MarkCreated(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero), Actor);

        User archivedUser = CreateUser("b@example.com");
        archivedUser.MarkCreated(new DateTimeOffset(2026, 1, 2, 8, 0, 0, TimeSpan.Zero), Actor);
        archivedUser.MarkDeleted(new DateTimeOffset(2026, 1, 3, 8, 0, 0, TimeSpan.Zero), Actor);

        var users = new FakeUserRepository([createdUser, archivedUser]);
        var handler = new GetActivityQueryHandler(
            users,
            new FakeDepartmentRepository(),
            new FakeProjectRepository(),
            new FakeTaskRepository());

        var userOnly = await handler.Handle(
            new GetActivityQuery("user", 100, AdminCaller),
            CancellationToken.None);

        Assert.Equal(3, userOnly.TotalCount);
        Assert.Equal(3, userOnly.Count);

        // Newest first: the deletion is followed by the two creations.
        Assert.Equal("deleted", userOnly.Activities[0].Action);
        Assert.Equal(Actor, userOnly.Activities[0].Actor);
        Assert.Equal(Actor, userOnly.Activities[2].Actor);
        Assert.All(userOnly.Activities, entry =>
        {
            Assert.Equal("user", entry.EntityType);
            Assert.StartsWith("Test", entry.EntityLabel, StringComparison.Ordinal);
            Assert.NotEqual(default, entry.TimestampUtc);
        });
    }

    [Fact]
    public async Task Handle_TaskEntryMentionsCompletionsWithTheStamp()
    {
        TaskItem task = CreateTask(Guid.NewGuid());
        task.MarkCreated(new DateTimeOffset(2026, 2, 1, 12, 0, 0, TimeSpan.Zero), Actor);
        task.ChangeStatus(TaskItemStatus.InProgress);
        task.ChangeStatus(TaskItemStatus.Review);
        task.ChangeStatus(TaskItemStatus.Completed);
        task.MarkModified(new DateTimeOffset(2026, 2, 2, 12, 0, 0, TimeSpan.Zero), OtherActor);

        var handler = new GetActivityQueryHandler(
            new FakeUserRepository(),
            new FakeDepartmentRepository(),
            new FakeProjectRepository(),
            new FakeTaskRepository([task]));

        var taskOnly = await handler.Handle(
            new GetActivityQuery("task", 100, AdminCaller),
            CancellationToken.None);

        Assert.Equal(3, taskOnly.TotalCount);
        Assert.Contains(taskOnly.Activities, entry => entry.Action == "created" && entry.Actor == Actor);
        Assert.Contains(taskOnly.Activities, entry => entry.Action == "completed");
        Assert.Contains(taskOnly.Activities, entry =>
            entry.Action == "completed" && entry.TimestampUtc == task.CompletedAtUtc);
        Assert.All(taskOnly.Activities, entry => Assert.Equal("task", entry.EntityType));
    }

    [Fact]
    public async Task Handle_ProjectLabelCarriesTheCode()
    {
        Project project = CreateProject();
        project.MarkCreated(new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero), Actor);

        var handler = new GetActivityQueryHandler(
            new FakeUserRepository(),
            new FakeDepartmentRepository(),
            new FakeProjectRepository([project]),
            new FakeTaskRepository());

        var response = await handler.Handle(
            new GetActivityQuery("project", 100, AdminCaller),
            CancellationToken.None);

        ActivityEntry entry = Assert.Single(response.Activities);
        Assert.Equal("created", entry.Action);
        Assert.Contains(project.Code, entry.EntityLabel, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_EntityTypeFilterNarrowsTheFeed()
    {
        User user = CreateUser("c@example.com");
        user.MarkCreated(DateTimeOffset.Parse("2026-04-01T00:00:00Z"), Actor);
        StampUpdateAndDeletion(user);
        Project project = CreateProject();
        project.MarkCreated(DateTimeOffset.Parse("2026-04-02T00:00:00Z"), Actor);
        TaskItem task = CreateTask(project.PublicId);
        task.MarkCreated(DateTimeOffset.Parse("2026-04-03T00:00:00Z"), Actor);

        var handler = new GetActivityQueryHandler(
            new FakeUserRepository([user]),
            new FakeDepartmentRepository(),
            new FakeProjectRepository([project]),
            new FakeTaskRepository([task]));

        var all = await handler.Handle(new GetActivityQuery(null, 100, AdminCaller), CancellationToken.None);
        var projectOnly = await handler.Handle(
            new GetActivityQuery("project", 100, AdminCaller),
            CancellationToken.None);
        var taskOnly = await handler.Handle(
            new GetActivityQuery("TASK", 100, AdminCaller),
            CancellationToken.None);

        // The user contributes three entries (created, updated, deleted); the
        // other families contribute one each.
        Assert.Equal(5, all.TotalCount);
        Assert.Equal(1, projectOnly.TotalCount);
        Assert.Equal("project", projectOnly.Activities[0].EntityType);
        Assert.Equal(1, taskOnly.TotalCount);
        Assert.Equal("task", taskOnly.Activities[0].EntityType);
    }

    private static void StampUpdateAndDeletion(User user)
    {
        user.MarkModified(DateTimeOffset.Parse("2026-04-01T12:00:00Z"), OtherActor);
        user.MarkDeleted(DateTimeOffset.Parse("2026-04-04T00:00:00Z"), Actor);
    }

    [Fact]
    public async Task Handle_LimitPagesAndCountsTheUnfilteredTotal()
    {
        User first = CreateUser("d@example.com");
        first.MarkCreated(DateTimeOffset.Parse("2026-05-01T00:00:00Z"), Actor);
        User second = CreateUser("e@example.com");
        second.MarkCreated(DateTimeOffset.Parse("2026-05-02T00:00:00Z"), Actor);

        var handler = new GetActivityQueryHandler(
            new FakeUserRepository([first, second]),
            new FakeDepartmentRepository(),
            new FakeProjectRepository(),
            new FakeTaskRepository());

        var singlePage = await handler.Handle(
            new GetActivityQuery("user", 1, AdminCaller),
            CancellationToken.None);

        Assert.Equal(2, singlePage.TotalCount);
        Assert.Equal(1, singlePage.Count);
        // The newest stamp wins the page.
        Assert.Equal(second.PublicId, singlePage.Activities[0].EntityPublicId);
    }

    [Fact]
    public async Task Handle_EmptyWorkspaceProducesAnEmptyFeed()
    {
        var handler = new GetActivityQueryHandler(
            new FakeUserRepository(),
            new FakeDepartmentRepository(),
            new FakeProjectRepository(),
            new FakeTaskRepository());

        var response = await handler.Handle(
            new GetActivityQuery(null, 50, AdminCaller),
            CancellationToken.None);

        Assert.Empty(response.Activities);
        Assert.Equal(0, response.Count);
        Assert.Equal(0, response.TotalCount);
    }
}
