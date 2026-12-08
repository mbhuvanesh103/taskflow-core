using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Users.Commands.DeleteUser;

/// <summary>
/// Soft-deletes a user. <paramref name="Caller"/> is derived from the validated
/// JWT in the API layer, never from the request body, so the Application layer
/// can enforce role and self-deletion rules independently of the endpoint policy.
/// </summary>
public sealed record DeleteUserCommand(
    string PublicId,
    string DeletedBy,
    CallerContext Caller
) : IRequest<DeleteUserResponse>;
