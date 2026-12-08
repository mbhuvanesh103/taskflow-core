using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Exceptions;

namespace EnterpriseTaskManagement.Tests.Domain;

public sealed class DepartmentTests
{
    [Fact]
    public void Create_NormalizesValues()
    {
        Department department = Department.Create("  Engineering  ", " eng-01 ", "  Builds things  ");

        Assert.Equal("Engineering", department.Name);
        Assert.Equal("ENG-01", department.Code);
        Assert.Equal("Builds things", department.Description);
        Assert.True(department.IsActive);
        Assert.NotEqual(Guid.Empty, department.PublicId);
        Assert.True(department.IsTransient);
    }

    [Fact]
    public void Create_TreatsBlankDescriptionAsNull()
    {
        Department department = Department.Create("HR", "HR", "   ");

        Assert.Null(department.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsEmptyName(string name)
    {
        Assert.Throws<DomainException>(() => Department.Create(name, "ENG"));
    }

    [Fact]
    public void Create_RejectsTooLongName()
    {
        Assert.Throws<DomainException>(
            () => Department.Create(new string('a', Department.MaxNameLength + 1), "ENG"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1ENG")]
    [InlineData("E")]
    [InlineData("ENG_SPACE")]
    [InlineData("ENG@")]
    public void Create_RejectsInvalidCode(string code)
    {
        Assert.Throws<DomainException>(() => Department.Create("Engineering", code));
    }

    [Fact]
    public void Create_RejectsTooLongCode()
    {
        Assert.Throws<DomainException>(
            () => Department.Create("Engineering", "E" + new string('A', Department.MaxCodeLength)));
    }

    [Fact]
    public void Create_RejectsTooLongDescription()
    {
        Assert.Throws<DomainException>(
            () => Department.Create(
                "Engineering",
                "ENG",
                new string('d', Department.MaxDescriptionLength + 1)));
    }

    [Fact]
    public void Update_RevalidatesAndReplacesValues()
    {
        Department department = Department.Create("Engineering", "ENG");

        department.Update("Research", "r-and-d", "  Labs  ", isActive: false);

        Assert.Equal("Research", department.Name);
        Assert.Equal("R-AND-D", department.Code);
        Assert.Equal("Labs", department.Description);
        Assert.False(department.IsActive);
    }

    [Fact]
    public void Delete_SoftDeletesAndDeactivatesIdempotently()
    {
        Department department = Department.Create("Engineering", "ENG");

        department.Delete("tester");
        DateTimeOffset? deletedAt = department.DeletedAtUtc;

        Assert.True(department.IsDeleted);
        Assert.False(department.IsActive);
        Assert.Equal("tester", department.DeletedBy);
        Assert.NotNull(deletedAt);

        department.Delete("other");

        Assert.Equal("tester", department.DeletedBy);
        Assert.Equal(deletedAt, department.DeletedAtUtc);
    }

    [Fact]
    public void ActivateAndDeactivate_ToggleState()
    {
        Department department = Department.Create("Engineering", "ENG");

        department.Deactivate();
        Assert.False(department.IsActive);

        department.Activate();
        Assert.True(department.IsActive);
    }
}
