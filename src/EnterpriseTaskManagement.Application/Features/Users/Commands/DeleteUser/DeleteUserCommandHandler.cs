using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Commands.DeleteUser;

public sealed class DeleteUserCommandHandler
    : IRequestHandler<DeleteUserCommand, DeleteUserResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteUserCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<DeleteUserResponse> Handle(
        DeleteUserCommand request,
        CancellationToken cancellationToken)
    {
        // Defence in depth: the endpoint is Admin-only, but the use case enforces
        // the same rule so no other entry point can bypass it.
        if (!request.Caller.IsAdmin)
        {
            throw new ForbiddenAccessException(
                "Only administrators can delete user accounts.");
        }

        if (!Guid.TryParse(request.PublicId, out Guid targetPublicId)
            || targetPublicId == Guid.Empty)
        {
            throw NotFoundException.For(nameof(User), request.PublicId, "public identifier");
        }

        if (targetPublicId == request.Caller.PublicId)
        {
            throw new ForbiddenAccessException("You cannot delete your own account.");
        }

        // The transaction and its locking read are what make concurrent removals
        // safe: the guarded count is taken first, so a second request waits here,
        // then observes the state left by the first one. Reading the target only
        // after the lock also makes a concurrent duplicate delete idempotent.
        await using IUnitOfWorkTransaction transaction =
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

        int activeAdmins = await _userRepository.CountActiveAdminsAsync(cancellationToken);

        User? user = await _userRepository.GetByPublicIdIncludingDeletedAsync(
            request.PublicId,
            cancellationToken);

        if (user is null)
        {
            throw NotFoundException.For(nameof(User), request.PublicId, "public identifier");
        }

        // Idempotent: repeating a delete is safe and must not look like a
        // different failure. The original attribution is preserved.
        if (user.IsDeleted)
        {
            return new DeleteUserResponse(
                user.PublicId.ToString(),
                "User was already deleted.");
        }

        if (user.Role == UserRole.Admin && user.IsActive && activeAdmins <= 1)
        {
            throw new ForbiddenAccessException(
                "The last active administrator cannot be deleted. " +
                "Add or activate another administrator first.");
        }

        user.Delete(request.DeletedBy);

        await _userRepository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new DeleteUserResponse(
            user.PublicId.ToString(),
            "User deleted successfully.");
    }
}
