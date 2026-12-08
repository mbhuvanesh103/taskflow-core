using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Tests.Persistence;

/// <summary>
/// Regression coverage for the audit attribution bug: persistence used to stamp
/// every change with the literal <c>system</c>, so the authenticated caller was
/// lost even when the controller supplied it.
/// </summary>
public sealed class AuditStampingTests
{
    private sealed record FakeCurrentUser(Guid? PublicId, string? Name) : ICurrentUser;

    private static ApplicationDbContext CreateContext(ICurrentUser? currentUser = null) =>
        new(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(
                    "Server=(localdb)\\mssqllocaldb;Database=TaskFlowAuditTests;Trusted_Connection=True;")
                .Options,
            currentUser);

    [Fact]
    public void StampAuditValues_UsesAuthenticatedUserForCreateUpdateAndDelete()
    {
        var caller = new FakeCurrentUser(Guid.NewGuid(), "Test Admin");
        using ApplicationDbContext context = CreateContext(caller);
        Department department = Department.Create("Engineering", "ENG");
        DateTimeOffset now = DateTimeOffset.UtcNow;

        context.Departments.Add(department);
        context.StampAuditValues(now);

        Assert.Equal("Test Admin", department.CreatedBy);
        Assert.Equal(now, department.CreatedAtUtc);

        context.Entry(department).State = EntityState.Modified;
        context.StampAuditValues(now);

        Assert.Equal("Test Admin", department.ModifiedBy);
        Assert.Equal(now, department.ModifiedAtUtc);

        context.Entry(department).State = EntityState.Deleted;
        context.StampAuditValues(now);

        Assert.True(department.IsDeleted);
        Assert.Equal("Test Admin", department.DeletedBy);
        Assert.Equal(now, department.DeletedAtUtc);

        // Hard deletes are converted to the soft-delete update.
        Assert.Equal(EntityState.Modified, context.Entry(department).State);
    }

    [Fact]
    public void StampAuditValues_FallsBackToPublicIdWhenNameIsMissing()
    {
        Guid publicId = Guid.NewGuid();
        using ApplicationDbContext context = CreateContext(new FakeCurrentUser(publicId, null));
        Department department = Department.Create("Human Resources", "HR");

        context.Departments.Add(department);
        context.StampAuditValues(DateTimeOffset.UtcNow);

        Assert.Equal(publicId.ToString("N"), department.CreatedBy);
    }

    [Fact]
    public void StampAuditValues_UsesSystemOnlyWhenNoCallerIsAvailable()
    {
        using ApplicationDbContext context = CreateContext();
        Department department = Department.Create("Finance", "FIN");

        context.Departments.Add(department);
        context.StampAuditValues(DateTimeOffset.UtcNow);

        Assert.Equal("system", department.CreatedBy);
    }
}
