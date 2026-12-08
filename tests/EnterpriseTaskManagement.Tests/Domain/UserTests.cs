using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.Events.Users;
using EnterpriseTaskManagement.Domain.Exceptions;
using EnterpriseTaskManagement.Domain.ValueObjects;

namespace EnterpriseTaskManagement.Tests.Domain;

public sealed class UserTests
{
    private static readonly Guid DepartmentId = Guid.NewGuid();

    private static User NewUser(Guid? publicId = null) =>
        User.Create(
            FullName.Create("Alan", "Turing"),
            Email.Create("alan@example.com"),
            EmployeeCode.Create("EMP000001"),
            DepartmentId,
            publicId);

    [Fact]
    public void Create_InitializesAggregateAndRaisesEvent()
    {
        Guid publicId = Guid.NewGuid();

        User user = NewUser(publicId);

        Assert.Equal(publicId, user.PublicId);
        Assert.Equal(DepartmentId, user.DepartmentId);
        Assert.True(user.IsActive);
        Assert.False(user.IsDeleted);
        Assert.Equal(UserRole.Employee, user.Role);
        Assert.Null(user.PasswordHash);
        Assert.False(user.HasPassword);
        Assert.True(user.IsTransient);
        Assert.Contains(user.DomainEvents, domainEvent => domainEvent is UserRegisteredDomainEvent);
    }

    [Fact]
    public void Create_RequiresDepartment()
    {
        Assert.Throws<DomainException>(
            () => User.Create(
                FullName.Create("Alan", "Turing"),
                Email.Create("alan@example.com"),
                EmployeeCode.Create("EMP000001"),
                Guid.Empty));
    }

    [Fact]
    public void TransferToDepartment_RejectsEmptyIdentifier()
    {
        User user = NewUser();

        Assert.Throws<DomainException>(() => user.TransferToDepartment(Guid.Empty));
        Assert.Equal(DepartmentId, user.DepartmentId);
    }

    [Fact]
    public void TransferDepartment_MovesUser()
    {
        User user = NewUser();
        Guid target = Guid.NewGuid();

        user.TransferDepartment(target);

        Assert.Equal(target, user.DepartmentId);
    }

    [Fact]
    public void ChangeEmail_RaisesEventOnlyWhenValueChanges()
    {
        User user = NewUser();
        user.ClearDomainEvents();

        user.ChangeEmail(Email.Create("alan@example.com"));
        Assert.Empty(user.DomainEvents);

        user.ChangeEmail(Email.Create("new@example.com"));

        Assert.Equal("new@example.com", user.Email.Value);
        Assert.Single(user.DomainEvents);
        Assert.IsType<UserEmailChangedDomainEvent>(user.DomainEvents.Single());
    }

    [Fact]
    public void ChangeRole_RejectsUndefinedRole()
    {
        User user = NewUser();

        Assert.Throws<DomainException>(() => user.ChangeRole((UserRole)99));
        Assert.Equal(UserRole.Employee, user.Role);
    }

    [Fact]
    public void ChangeRole_AssignsKnownRole()
    {
        User user = NewUser();

        user.ChangeRole(UserRole.Admin);

        Assert.Equal(UserRole.Admin, user.Role);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetPasswordHash_RejectsEmptyValue(string? value)
    {
        User user = NewUser();

        Assert.Throws<DomainException>(() => user.SetPasswordHash(value!));
        Assert.False(user.HasPassword);
    }

    [Fact]
    public void SetPasswordHash_StoresOpaqueValue()
    {
        User user = NewUser();

        user.SetPasswordHash("PBKDF2-SHA256.1.salt.subkey");

        Assert.True(user.HasPassword);
        Assert.Equal("PBKDF2-SHA256.1.salt.subkey", user.PasswordHash);
    }

    [Fact]
    public void Delete_SoftDeletesAndDeactivatesIdempotently()
    {
        User user = NewUser();

        user.Delete("tester");
        DateTimeOffset? deletedAt = user.DeletedAtUtc;

        Assert.True(user.IsDeleted);
        Assert.False(user.IsActive);
        Assert.Equal("tester", user.DeletedBy);
        Assert.NotNull(deletedAt);

        user.Delete("someone-else");

        Assert.Equal("tester", user.DeletedBy);
        Assert.Equal(deletedAt, user.DeletedAtUtc);
    }

    [Fact]
    public void ActivateAndDeactivate_ToggleState()
    {
        User user = NewUser();

        user.Deactivate();
        Assert.False(user.IsActive);

        user.Activate();
        Assert.True(user.IsActive);
    }
}
