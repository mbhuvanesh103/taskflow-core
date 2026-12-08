using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.CreateDepartment;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.DeleteDepartment;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.UpdateDepartment;
using EnterpriseTaskManagement.Application.Features.Departments.Queries.GetAllDepartments;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.GetAllProjects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.AssignTask;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.ChangeTaskStatus;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.CreateTask;
using EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetAllTasks;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.DeleteTask;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.UpdateTask;
using EnterpriseTaskManagement.Application.Features.Users.Commands.CreateUser;
using EnterpriseTaskManagement.Application.Features.Users.Commands.DeleteUser;
using EnterpriseTaskManagement.Application.Features.Users.Commands.UpdateUser;
using EnterpriseTaskManagement.Application.Features.Users.Queries.GetAllUsers;
using EnterpriseTaskManagement.Domain.Entities.Users;

using FluentValidation.Results;

namespace EnterpriseTaskManagement.Tests.Application;

public sealed class ValidatorTests
{
    private static readonly Guid DepartmentId = Guid.NewGuid();
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid ManagerId = Guid.NewGuid();

    private static readonly CallerContext AdminCaller = new(Guid.NewGuid(), UserRole.Admin);
    private static readonly CallerContext ManagerCaller = new(Guid.NewGuid(), UserRole.Manager);

    [Fact]
    public void CreateUser_AcceptsValidCommand()
    {
        var validator = new CreateUserValidator();

        ValidationResult result = validator.Validate(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000123",
                DepartmentId,
                Caller: AdminCaller));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateUser_RejectsMissingFieldsAndBadEmployeeCode()
    {
        var validator = new CreateUserValidator();

        ValidationResult result = validator.Validate(
            new CreateUserCommand(
                "",
                "",
                "not-an-email",
                "12345",
                Guid.Empty,
                Caller: AdminCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.FirstName));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.LastName));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.Email));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.EmployeeCode));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.DepartmentId));
    }

    [Fact]
    public void CreateUser_AcceptsAdminRoleAndPassword()
    {
        var validator = new CreateUserValidator();

        ValidationResult result = validator.Validate(
            new CreateUserCommand(
                "Test",
                "Admin",
                "test1@gmail.com",
                "EMP000003",
                DepartmentId,
                UserRole.Admin,
                "Unit-Test-Password-9",
                Caller: AdminCaller));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateUser_RejectsShortPassword()
    {
        var validator = new CreateUserValidator();

        ValidationResult result = validator.Validate(
            new CreateUserCommand(
                "Test",
                "Admin",
                "test1@gmail.com",
                "EMP000003",
                DepartmentId,
                UserRole.Admin,
                "short",
                Caller: AdminCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.Password));
    }

    [Fact]
    public void UpdateUser_AcceptsValidCommandWithoutIsActive()
    {
        var validator = new UpdateUserValidator();

        ValidationResult result = validator.Validate(
            new UpdateUserCommand(
                Guid.NewGuid().ToString("N"),
                "Ada",
                "Lovelace",
                "ada@example.com",
                DepartmentId,
                Caller: AdminCaller));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateUser_RejectsMissingPublicId()
    {
        var validator = new UpdateUserValidator();

        ValidationResult result = validator.Validate(
            new UpdateUserCommand(
                "",
                "Ada",
                "Lovelace",
                "ada@example.com",
                DepartmentId,
                Caller: AdminCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateUserCommand.PublicId));
    }

    [Fact]
    public void UpdateUser_RejectsBadEmployeeCodeAndUnknownRole()
    {
        var validator = new UpdateUserValidator();

        ValidationResult result = validator.Validate(
            new UpdateUserCommand(
                Guid.NewGuid().ToString("N"),
                "Ada",
                "Lovelace",
                "ada@example.com",
                DepartmentId,
                EmployeeCode: "12345",
                Role: (UserRole)99,
                Caller: AdminCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateUserCommand.EmployeeCode));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateUserCommand.Role));
    }

    [Fact]
    public void UpdateUser_RequiresCallerIdentity()
    {
        var validator = new UpdateUserValidator();

        ValidationResult result = validator.Validate(
            new UpdateUserCommand(
                Guid.NewGuid().ToString("N"),
                "Ada",
                "Lovelace",
                "ada@example.com",
                DepartmentId));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateUserCommand.Caller));
    }

    [Fact]
    public void CreateUser_RequiresCallerIdentity()
    {
        var validator = new CreateUserValidator();

        ValidationResult result = validator.Validate(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000123",
                DepartmentId));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.Caller));
    }

    [Fact]
    public void GetAllUsers_RejectsOverlongSearchAndUnknownRole()
    {
        var validator = new GetAllUsersValidator();

        ValidationResult result = validator.Validate(
            new GetAllUsersQuery(
                Search: new string('a', 101),
                Role: (UserRole)99));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetAllUsersQuery.Search));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetAllUsersQuery.Role));
    }

    [Fact]
    public void GetAllUsers_AcceptsEmptyFilters()
    {
        var validator = new GetAllUsersValidator();

        ValidationResult result = validator.Validate(new GetAllUsersQuery());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void DeleteUser_RequiresPublicIdAndActor()
    {
        var validator = new DeleteUserValidator();

        ValidationResult result = validator.Validate(new DeleteUserCommand("", "", AdminCaller));

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void CreateDepartment_AcceptsValidCommand()
    {
        var validator = new CreateDepartmentValidator();

        ValidationResult result = validator.Validate(
            new CreateDepartmentCommand("Engineering", "ENG-01", "Builds things"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "ENG")]
    [InlineData("Engineering", "1ENG")]
    [InlineData("Engineering", "")]
    public void CreateDepartment_RejectsInvalidInput(string name, string code)
    {
        var validator = new CreateDepartmentValidator();

        ValidationResult result = validator.Validate(
            new CreateDepartmentCommand(name, code, null));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void UpdateDepartment_RejectsMissingPublicId()
    {
        var validator = new UpdateDepartmentValidator();

        ValidationResult result = validator.Validate(
            new UpdateDepartmentCommand("", "Engineering", "ENG", null, true));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateDepartmentCommand.PublicId));
    }

    [Fact]
    public void DeleteDepartment_RequiresPublicIdAndActor()
    {
        var validator = new DeleteDepartmentValidator();

        ValidationResult result = validator.Validate(new DeleteDepartmentCommand("", ""));

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void GetAllDepartments_RejectsOverlongSearch()
    {
        var validator = new GetAllDepartmentsValidator();

        ValidationResult result = validator.Validate(
            new GetAllDepartmentsQuery(Search: new string('a', 101)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetAllDepartmentsQuery.Search));
    }

    [Fact]
    public void GetAllDepartments_AcceptsEmptyFilters()
    {
        var validator = new GetAllDepartmentsValidator();

        Assert.True(validator.Validate(new GetAllDepartmentsQuery()).IsValid);
    }

    [Fact]
    public void GetAllProjects_RejectsOverlongSearch()
    {
        var validator = new GetAllProjectsValidator();

        ValidationResult result = validator.Validate(
            new GetAllProjectsQuery(Search: new string('a', 101)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetAllProjectsQuery.Search));
    }

    [Fact]
    public void GetAllTasks_RejectsOverlongSearch()
    {
        var validator = new GetAllTasksValidator();

        ValidationResult result = validator.Validate(
            new GetAllTasksQuery(Search: new string('a', 101), Caller: new CallerContext(Guid.NewGuid(), UserRole.Admin)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetAllTasksQuery.Search));
    }

    [Fact]
    public void GetAllTasks_AcceptsEmptyFilters()
    {
        var validator = new GetAllTasksValidator();

        Assert.True(validator.Validate(
            new GetAllTasksQuery(Caller: new CallerContext(Guid.NewGuid(), UserRole.Admin))).IsValid);
    }

    [Fact]
    public void GetAllTasks_RejectsMissingCaller()
    {
        var validator = new GetAllTasksValidator();

        ValidationResult result = validator.Validate(new GetAllTasksQuery(Caller: null!));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetAllTasksQuery.Caller));
    }

    [Fact]
    public void GetAllProjects_AcceptsEmptyFilters()
    {
        var validator = new GetAllProjectsValidator();

        Assert.True(validator.Validate(new GetAllProjectsQuery()).IsValid);
    }

    [Fact]
    public void CreateProject_AcceptsValidCommandForAdmin()
    {
        var validator = new CreateProjectValidator();

        ValidationResult result = validator.Validate(new CreateProjectCommand(
            Name: "Apollo",
            Code: "APOLLO",
            DepartmentId: DepartmentId,
            ManagerId: ManagerId,
            Description: "Moon mission",
            Status: "Planned",
            StartDateUtc: null,
            TargetEndDateUtc: null,
            Caller: AdminCaller));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateProject_RejectsMissingNameBadCodeAndUnknownStatus()
    {
        var validator = new CreateProjectValidator();

        ValidationResult result = validator.Validate(new CreateProjectCommand(
            Name: "",
            Code: "1INVALID",
            DepartmentId: DepartmentId,
            ManagerId: ManagerId,
            Description: null,
            Status: "Launching",
            StartDateUtc: null,
            TargetEndDateUtc: null,
            Caller: AdminCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateProjectCommand.Name));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateProjectCommand.Code));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateProjectCommand.Status));
    }

    [Fact]
    public void CreateProject_RequiresManagerForAnAdmin()
    {
        var validator = new CreateProjectValidator();

        ValidationResult result = validator.Validate(new CreateProjectCommand(
            "Apollo", "APOLLO", DepartmentId, Guid.Empty, null, "Planned", null, null, AdminCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateProjectCommand.ManagerId));
    }

    [Fact]
    public void CreateProject_AllowsAManagerCallerToOmitManagerId()
    {
        var validator = new CreateProjectValidator();

        ValidationResult result = validator.Validate(new CreateProjectCommand(
            "Apollo", "APOLLO", DepartmentId, Guid.Empty, null, "Planned", null, null, ManagerCaller));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateProject_RejectsMissingPublicIdAndUnknownStatus()
    {
        var validator = new UpdateProjectValidator();

        ValidationResult result = validator.Validate(new UpdateProjectCommand(
            PublicId: "",
            Name: "Apollo",
            Code: "APOLLO",
            DepartmentId: DepartmentId,
            ManagerId: ManagerId,
            Description: null,
            Status: "Launching",
            StartDateUtc: null,
            TargetEndDateUtc: null,
            Caller: AdminCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateProjectCommand.PublicId));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateProjectCommand.Status));
    }

    [Fact]
    public void DeleteProject_RequiresPublicIdActorAndCaller()
    {
        var validator = new DeleteProjectValidator();

        ValidationResult result = validator.Validate(
            new DeleteProjectCommand("", "", null!));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(DeleteProjectCommand.PublicId));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(DeleteProjectCommand.DeletedBy));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(DeleteProjectCommand.Caller));
    }

    [Fact]
    public void CreateTask_AcceptsValidCommand()
    {
        var validator = new CreateTaskValidator();

        ValidationResult result = validator.Validate(new CreateTaskCommand(
            Title: "Write the runbook",
            ProjectId: ProjectId,
            Description: "Operational steps",
            AssignedUserId: null,
            Priority: "High",
            DueDateUtc: null,
            Caller: ManagerCaller));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateTask_RejectsEmptyTitleMissingProjectAndUnknownPriority()
    {
        var validator = new CreateTaskValidator();

        ValidationResult result = validator.Validate(new CreateTaskCommand(
            Title: "",
            ProjectId: Guid.Empty,
            Description: null,
            AssignedUserId: null,
            Priority: "Whenever",
            DueDateUtc: null,
            Caller: AdminCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateTaskCommand.Title));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateTaskCommand.ProjectId));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateTaskCommand.Priority));
    }

    [Fact]
    public void UpdateTask_RejectsMissingPublicIdAndUnknownPriority()
    {
        var validator = new UpdateTaskValidator();

        ValidationResult result = validator.Validate(new UpdateTaskCommand(
            PublicId: "",
            Title: "Write the runbook",
            Description: null,
            Priority: "Whenever",
            DueDateUtc: null,
            Caller: ManagerCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateTaskCommand.PublicId));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateTaskCommand.Priority));
    }

    [Fact]
    public void AssignTask_RequiresPublicIdAndCaller()
    {
        var validator = new AssignTaskValidator();

        ValidationResult result = validator.Validate(
            new AssignTaskCommand("", Guid.NewGuid(), null!));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(AssignTaskCommand.PublicId));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(AssignTaskCommand.Caller));
    }

    [Fact]
    public void ChangeTaskStatus_RejectsUnknownStatus()
    {
        var validator = new ChangeTaskStatusValidator();

        ValidationResult result = validator.Validate(new ChangeTaskStatusCommand(
            Guid.NewGuid().ToString("N"), "Doing", ManagerCaller));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ChangeTaskStatusCommand.Status));
    }

    [Fact]
    public void ChangeTaskStatus_AcceptsKnownStatus()
    {
        var validator = new ChangeTaskStatusValidator();

        ValidationResult result = validator.Validate(new ChangeTaskStatusCommand(
            Guid.NewGuid().ToString("N"), "InProgress", ManagerCaller));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void DeleteTask_RequiresPublicIdActorAndCaller()
    {
        var validator = new DeleteTaskValidator();

        ValidationResult result = validator.Validate(new DeleteTaskCommand("", "", null!));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(DeleteTaskCommand.PublicId));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(DeleteTaskCommand.DeletedBy));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(DeleteTaskCommand.Caller));
    }
}
