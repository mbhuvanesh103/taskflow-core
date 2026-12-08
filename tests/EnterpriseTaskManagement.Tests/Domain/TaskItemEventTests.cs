using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Events;
using EnterpriseTaskManagement.Domain.Events.Tasks;
using EnterpriseTaskManagement.Domain.Exceptions;

namespace EnterpriseTaskManagement.Tests.Domain;

/// <summary>
/// Task workflow transitions raise the domain events the notification/audit
/// pipeline consumes. Events are collected on the aggregate (in order, only for
/// the transitions that actually happened) and are drained exactly once.
/// </summary>
public sealed class TaskItemEventTests
{
    [Fact]
    public void AssignTo_RaisesAssignedEvent()
    {
        var project = Project.Create("Apollo", "APOLLO", Guid.NewGuid(), Guid.NewGuid());
        Guid assignee = Guid.NewGuid();
        TaskItem task = TaskItem.Create("Write the runbook", project.PublicId);

        task.AssignTo(assignee);

        TaskAssignedDomainEvent raised = Assert.IsType<TaskAssignedDomainEvent>(
            Assert.Single(task.DomainEvents));
        Assert.Equal(task.PublicId, raised.TaskPublicId);
        Assert.Equal(project.PublicId, raised.ProjectPublicId);
        Assert.Equal(assignee, raised.AssignedUserId);
        Assert.NotEqual(default, raised.OccurredOnUtc);
    }

    [Fact]
    public void Unassign_RaisesUnassignedEvent()
    {
        Guid assignee = Guid.NewGuid();
        TaskItem task = TaskItem.Create("Write the runbook", Guid.NewGuid(), assignedUserId: assignee);

        task.Unassign();

        TaskUnassignedDomainEvent raised = Assert.IsType<TaskUnassignedDomainEvent>(
            Assert.Single(task.DomainEvents));
        Assert.Equal(task.PublicId, raised.TaskPublicId);
        Assert.Null(task.AssignedUserId);
    }

    [Fact]
    public void Completing_RaisesCompletedEvent_ExactlyOnce()
    {
        Guid assignee = Guid.NewGuid();
        var task = TaskItem.Create(
            "Write the runbook",
            Guid.NewGuid(),
            assignedUserId: assignee);
        task.AssignTo(assignee); // raises assigned
        task.DrainDomainEvents();
        Assert.Empty(task.DomainEvents);

        task.ChangeStatus(TaskItemStatus.InProgress);
        Assert.Empty(task.DomainEvents);

        task.ChangeStatus(TaskItemStatus.Review);
        task.ChangeStatus(TaskItemStatus.Completed);

        TaskCompletedDomainEvent raised = Assert.IsType<TaskCompletedDomainEvent>(
            Assert.Single(task.DomainEvents));
        Assert.Equal(assignee, raised.AssignedUserId);
        Assert.NotNull(task.CompletedAtUtc);
        Assert.Equal(task.CompletedAtUtc, raised.OccurredOnUtc);
    }

    [Fact]
    public void NonTerminalTransitions_RaiseNothing()
    {
        Guid assignee = Guid.NewGuid();
        TaskItem task = TaskItem.Create("Write the runbook", Guid.NewGuid(), assignedUserId: assignee);

        task.ChangeStatus(TaskItemStatus.InProgress);
        task.ChangeStatus(TaskItemStatus.Blocked);
        task.ChangeStatus(TaskItemStatus.InProgress);

        Assert.Empty(task.DomainEvents);
    }

    [Fact]
    public void DrainDomainEvents_ReturnsEventsInOrderAndClears()
    {
        Guid assignee = Guid.NewGuid();
        TaskItem task = TaskItem.Create("Write the runbook", Guid.NewGuid(), assignedUserId: assignee);

        task.AssignTo(assignee);
        task.ChangeStatus(TaskItemStatus.InProgress);
        task.ChangeStatus(TaskItemStatus.Review);
        task.ChangeStatus(TaskItemStatus.Completed);

        IDomainEvent[] drained = task.DrainDomainEvents();

        Assert.Equal(2, drained.Length);
        Assert.IsType<TaskAssignedDomainEvent>(drained[0]);
        Assert.IsType<TaskCompletedDomainEvent>(drained[1]);
        Assert.Empty(task.DomainEvents);
        Assert.Empty(task.DrainDomainEvents());
    }

    [Fact]
    public void CompletedTask_CannotBeReassignedOrMoved()
    {
        Guid assignee = Guid.NewGuid();
        var task = TaskItem.Create(
            "Write the runbook",
            Guid.NewGuid(),
            assignedUserId: assignee);

        task.ChangeStatus(TaskItemStatus.InProgress);
        task.ChangeStatus(TaskItemStatus.Review);
        task.ChangeStatus(TaskItemStatus.Completed);
        task.DrainDomainEvents();

        Assert.Throws<DomainException>(() => task.AssignTo(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => task.ChangeStatus(TaskItemStatus.InProgress));
    }
}
