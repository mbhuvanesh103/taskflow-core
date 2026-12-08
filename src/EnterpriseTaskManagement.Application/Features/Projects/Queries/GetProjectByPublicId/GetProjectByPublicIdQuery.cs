using EnterpriseTaskManagement.Application.Common.Models;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.GetProjectByPublicId;

public sealed record GetProjectByPublicIdQuery(string PublicId) : IRequest<Common.Models.ProjectDetail>;
