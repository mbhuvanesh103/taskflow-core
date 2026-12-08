using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Commands.UpdateUser;

public sealed class UpdateUserCommandHandler
    : IRequestHandler<UpdateUserCommand, UserSummary>
{
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateUserCommandHandler(
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserSummary> Handle(
        UpdateUserCommand request,
        CancellationToken cancellationToken)
    {
        // Defence in depth: the endpoint is Admin-only, but role changes are
        // privileged and must never be possible from another entry point.
        if (request.Caller is not { IsAdmin: true })
        {
            throw new ForbiddenAccessException(
                "Only administrators can update user accounts.");
        }

        var name = FullName.Create(request.FirstName, request.LastName);
        var email = Email.Create(request.Email);
        EmployeeCode? employeeCode = request.EmployeeCode is null
            ? null
            : EmployeeCode.Create(request.EmployeeCode);

        Department? department = await _departmentRepository.GetByPublicIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null)
        {
            throw NotFoundException.For("Department", request.DepartmentId, "public identifier");
        }

        // Any request that may remove administrator access takes the guarded
        // path. The decision is never made from an unlocked read: the locking
        // count is acquired first, then the account is re-read inside the same
        // transaction, so a concurrent delete/deactivate/demotion cannot both
        // pass.
        if (request.IsActive is false || request.Role.HasValue)
        {
            return await UpdateGuardedAsync(
                request,
                name,
                email,
                employeeCode,
                department,
                cancellationToken);
        }

        User? user = await _userRepository.GetByPublicIdAsync(
            request.PublicId,
            cancellationToken);

        if (user is null)
        {
            throw NotFoundException.For("User", request.PublicId, "public identifier");
        }

        await EnsureUniqueAsync(user, email, employeeCode, cancellationToken);
        EnsureDepartmentTransferAllowed(user, request, department);

        ApplyChanges(user, name, email, employeeCode, request);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return UserSummary.FromUser(user, department.Name);
    }

    private async Task<UserSummary> UpdateGuardedAsync(
        UpdateUserCommand request,
        FullName name,
        Email email,
        EmployeeCode? employeeCode,
        Department department,
        CancellationToken cancellationToken)
    {
        await using IUnitOfWorkTransaction transaction =
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

        int activeAdmins = await _userRepository.CountActiveAdminsAsync(cancellationToken);

        User? user = await _userRepository.GetByPublicIdAsync(
            request.PublicId,
            cancellationToken);

        if (user is null)
        {
            throw NotFoundException.For("User", request.PublicId, "public identifier");
        }

        await EnsureUniqueAsync(user, email, employeeCode, cancellationToken);
        EnsureDepartmentTransferAllowed(user, request, department);

        // Changing either the active flag or the role can remove administrator
        // access. Only an account that is currently an active admin can reduce
        // the count, and the last one may never be removed or demoted.
        bool losesAdminAccess = user.Role == UserRole.Admin
            && user.IsActive
            && (request.IsActive is false
                || (request.Role is { } newRole && newRole != UserRole.Admin));

        if (losesAdminAccess && activeAdmins <= 1)
        {
            throw new ForbiddenAccessException(
                "The last active administrator cannot be deactivated or lose the " +
                "administrator role. Add or activate another administrator first.");
        }

        ApplyChanges(user, name, email, employeeCode, request);

        await _userRepository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return UserSummary.FromUser(user, department.Name);
    }

    /// <summary>
    /// Moving a member into an inactive department would silently grow an
    /// organizational unit that is being phased out. Staying in the same
    /// (inactive) department is allowed so ordinary profile edits keep working.
    /// </summary>
    private static void EnsureDepartmentTransferAllowed(
        User user,
        UpdateUserCommand request,
        Department department)
    {
        if (!department.IsActive && user.DepartmentId != request.DepartmentId)
        {
            throw new ConflictException(
                "Inactive departments cannot receive members. Choose an active department.");
        }
    }

    private async Task EnsureUniqueAsync(
        User user,
        Email email,
        EmployeeCode? employeeCode,
        CancellationToken cancellationToken)
    {
        if (await _userRepository.EmailExistsAsync(email.Value, user.PublicId, cancellationToken))
        {
            throw ConflictException.Duplicate("User", "email", email.Value);
        }

        if (employeeCode is not null
            && await _userRepository.EmployeeCodeExistsAsync(
                employeeCode.Value,
                user.PublicId,
                cancellationToken))
        {
            throw ConflictException.Duplicate(
                "User",
                "employee code",
                employeeCode.Value);
        }
    }

    private static void ApplyChanges(
        User user,
        FullName name,
        Email email,
        EmployeeCode? employeeCode,
        UpdateUserCommand request)
    {
        user.ChangeName(name);
        user.ChangeEmail(email);
        user.TransferDepartment(request.DepartmentId);

        if (employeeCode is not null)
        {
            user.ChangeEmployeeCode(employeeCode);
        }

        if (request.Role is { } role)
        {
            user.ChangeRole(role);
        }

        if (request.IsActive is { } isActive)
        {
            if (isActive)
            {
                user.Activate();
            }
            else
            {
                user.Deactivate();
            }
        }
    }
}
