using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Queries.GetDepartmentByPublicId;

public sealed record GetDepartmentByPublicIdQuery(
    string PublicId
) : IRequest<Common.Models.DepartmentDetail>;
