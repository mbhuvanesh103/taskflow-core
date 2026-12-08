using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Authentication;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Commands.CreateUser;

public sealed class CreateUserCommandHandler
    : IRequestHandler<CreateUserCommand, UserSummary>
{
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IPasswordHasher _passwordHasher;

    public CreateUserCommandHandler(
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserSummary> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken)
    {
        // Defence in depth: the endpoint is Admin-only, but role assignment is a
        // privileged operation and the use case enforces the same rule.
        if (request.Caller is not { IsAdmin: true })
        {
            throw new ForbiddenAccessException(
                "Only administrators can create user accounts.");
        }

        var name = FullName.Create(request.FirstName, request.LastName);
        var email = Email.Create(request.Email);
        var employeeCode = EmployeeCode.Create(request.EmployeeCode);

        Department? department = await _departmentRepository.GetByPublicIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null)
        {
            throw NotFoundException.For("Department", request.DepartmentId, "public identifier");
        }

        // An inactive department may not gain members: using it would silently
        // grow an organizational unit that is being phased out.
        if (!department.IsActive)
        {
            throw new ConflictException(
                "Inactive departments cannot receive new members. Choose an active department.");
        }

        if (await _userRepository.EmailExistsAsync(email.Value, null, cancellationToken))
        {
            throw ConflictException.Duplicate("User", "email", email.Value);
        }

        if (await _userRepository.EmployeeCodeExistsAsync(employeeCode.Value, null, cancellationToken))
        {
            throw ConflictException.Duplicate("User", "employee code", employeeCode.Value);
        }

        var user = User.Create(name, email, employeeCode, request.DepartmentId);

        if (request.Role is { } role)
        {
            user.ChangeRole(role);
        }

        if (request.IsActive is false)
        {
            user.Deactivate();
        }

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.SetPasswordHash(_passwordHasher.Hash(request.Password));
        }

        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return UserSummary.FromUser(user, department.Name);
    }
}
