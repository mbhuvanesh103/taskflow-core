using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;

public sealed record DeleteProjectCommand(
    string PublicId,
    string DeletedBy,
    CallerContext Caller
) : IRequest<DeleteProjectResponse>;
