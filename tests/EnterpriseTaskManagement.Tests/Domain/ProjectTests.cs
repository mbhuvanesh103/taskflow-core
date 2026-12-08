using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Exceptions;

namespace EnterpriseTaskManagement.Tests.Domain;

public sealed class ProjectTests
{
    private static readonly Guid DepartmentId = Guid.NewGuid();
    private static readonly Guid ManagerId = Guid.NewGuid();

    private static Project NewProject(string code = "APOLLO") =>
        Project.Create("Apollo", code, DepartmentId, ManagerId);

    [Fact]
    public void Create_InitializesAggregate()
    {
        Project project = NewProject();

        Assert.NotEqual(Guid.Empty, project.PublicId);
        Assert.Equal("Apollo", project.Name);
        Assert.Equal("APOLLO", project.Code);
        Assert.Equal(DepartmentId, project.DepartmentId);
        Assert.Equal(ManagerId, project.ManagerId);
        Assert.Equal(ProjectStatus.Planned, project.Status);
        Assert.True(project.IsOpen);
        Assert.True(project.IsTransient);
        Assert.False(project.IsDeleted);
    }

    [Fact]
    public void Create_NormalizesNameCodeAndDescription()
    {
        Project project = Project.Create(
            "  Apollo  ",
            " apollo-2 ",
            DepartmentId,
            ManagerId,
            "  Moon mission  ");

        Assert.Equal("Apollo", project.Name);
        Assert.Equal("APOLLO-2", project.Code);
        Assert.Equal("Moon mission", project.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsEmptyName(string name)
    {
        Assert.Throws<DomainException>(
            () => Project.Create(name, "APOLLO", DepartmentId, ManagerId));
    }

    [Theory]
    [InlineData("A")]
    [InlineData("1APOLLO")]
    [InlineData("APOLLO SPACE")]
    [InlineData("APOLLO@")]
    public void Create_RejectsInvalidCode(string code)
    {
        Assert.Throws<DomainException>(
            () => Project.Create("Apollo", code, DepartmentId, ManagerId));
    }

    [Fact]
    public void Create_RejectsScheduleEndingBeforeStart()
    {
        DateTimeOffset start = DateTimeOffset.UtcNow;

        Assert.Throws<DomainException>(
            () => Project.Create(
                "Apollo",
                "APOLLO",
                DepartmentId,
                ManagerId,
                startDateUtc: start,
                targetEndDateUtc: start.AddDays(-1)));
    }

    [Fact]
    public void ChangeStatus_RejectsLeavingTerminalState()
    {
        Project project = NewProject();

        project.ChangeStatus(ProjectStatus.Completed);

        Assert.False(project.IsOpen);
        Assert.Throws<DomainException>(() => project.ChangeStatus(ProjectStatus.Active));
    }

    [Fact]
    public void Delete_CancelsAndSoftDeletesIdempotently()
    {
        Project project = NewProject();

        project.Delete("tester");
        DateTimeOffset? deletedAt = project.DeletedAtUtc;

        Assert.True(project.IsDeleted);
        Assert.Equal(ProjectStatus.Cancelled, project.Status);
        Assert.Equal("tester", project.DeletedBy);
        Assert.NotNull(deletedAt);

        project.Delete("someone-else");

        Assert.Equal("tester", project.DeletedBy);
        Assert.Equal(deletedAt, project.DeletedAtUtc);
    }

    [Fact]
    public void IsManagedBy_ComparesPublicId()
    {
        Project project = NewProject();

        Assert.True(project.IsManagedBy(ManagerId));
        Assert.False(project.IsManagedBy(Guid.NewGuid()));
    }

    [Fact]
    public void ReassignManager_RejectsEmptyIdentifier()
    {
        Project project = NewProject();

        Assert.Throws<DomainException>(() => project.ReassignManager(Guid.Empty));
        Assert.Equal(ManagerId, project.ManagerId);
    }
}
