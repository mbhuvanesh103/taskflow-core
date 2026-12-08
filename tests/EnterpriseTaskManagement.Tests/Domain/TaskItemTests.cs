using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Exceptions;

namespace EnterpriseTaskManagement.Tests.Domain;

public sealed class TaskItemTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid AssigneeId = Guid.NewGuid();

    private static TaskItem NewTask() =>
        TaskItem.Create("Write the runbook", ProjectId);

    [Fact]
    public void Create_InitializesAggregate()
    {
        TaskItem task = NewTask();

        Assert.NotEqual(Guid.Empty, task.PublicId);
        Assert.Equal("Write the runbook", task.Title);
        Assert.Equal(ProjectId, task.ProjectId);
        Assert.Null(task.AssignedUserId);
        Assert.Equal(TaskPriority.Medium, task.Priority);
        Assert.Equal(TaskItemStatus.Todo, task.Status);
        Assert.True(task.IsOpen);
        Assert.False(task.IsAssigned);
        Assert.True(task.IsTransient);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsEmptyTitle(string title)
    {
        Assert.Throws<DomainException>(() => TaskItem.Create(title, ProjectId));
    }

    [Fact]
    public void AssignTo_RequiresNonEmptyIdentifier()
    {
        TaskItem task = NewTask();

        Assert.Throws<DomainException>(() => task.AssignTo(Guid.Empty));
        Assert.False(task.IsAssigned);
    }

    [Fact]
    public void Unassign_IsRejectedWhileWorkIsInProgress()
    {
        TaskItem task = NewTask();
        task.AssignTo(AssigneeId);
        task.ChangeStatus(TaskItemStatus.InProgress);

        Assert.Throws<DomainException>(task.Unassign);
        Assert.True(task.IsAssigned);
    }

    [Fact]
    public void ChangeStatus_RequiresAnAssigneeBeyondTodo()
    {
        TaskItem task = NewTask();

        Assert.Throws<DomainException>(() => task.ChangeStatus(TaskItemStatus.InProgress));
        Assert.Equal(TaskItemStatus.Todo, task.Status);
    }

    [Fact]
    public void ChangeStatus_FollowsWorkflowAndStampsCompletion()
    {
        TaskItem task = NewTask();
        task.AssignTo(AssigneeId);

        task.ChangeStatus(TaskItemStatus.InProgress);
        task.ChangeStatus(TaskItemStatus.Review);
        task.ChangeStatus(TaskItemStatus.Completed);

        Assert.Equal(TaskItemStatus.Completed, task.Status);
        Assert.False(task.IsOpen);
        Assert.NotNull(task.CompletedAtUtc);
    }

    [Fact]
    public void ChangeStatus_RejectsUnknownTransition()
    {
        TaskItem task = NewTask();
        task.AssignTo(AssigneeId);

        Assert.Throws<DomainException>(() => task.ChangeStatus(TaskItemStatus.Review));
        Assert.Equal(TaskItemStatus.Todo, task.Status);
    }

    [Fact]
    public void Update_RejectsCompletedTask()
    {
        TaskItem task = NewTask();
        task.AssignTo(AssigneeId);
        task.ChangeStatus(TaskItemStatus.InProgress);
        task.ChangeStatus(TaskItemStatus.Review);
        task.ChangeStatus(TaskItemStatus.Completed);

        Assert.Throws<DomainException>(
            () => task.Update("New title", null, TaskPriority.High, null));
    }

    [Fact]
    public void Delete_SoftDeletesIdempotently()
    {
        TaskItem task = NewTask();

        task.Delete("tester");
        DateTimeOffset? deletedAt = task.DeletedAtUtc;

        Assert.True(task.IsDeleted);
        Assert.Equal("tester", task.DeletedBy);
        Assert.NotNull(deletedAt);

        task.Delete("other");

        Assert.Equal("tester", task.DeletedBy);
        Assert.Equal(deletedAt, task.DeletedAtUtc);
    }

    [Fact]
    public void IsAssignedTo_ComparesPublicId()
    {
        TaskItem task = NewTask();
        task.AssignTo(AssigneeId);

        Assert.True(task.IsAssignedTo(AssigneeId));
        Assert.False(task.IsAssignedTo(Guid.NewGuid()));
    }
}
