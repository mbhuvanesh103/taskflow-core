using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Commands.DeleteDepartment;

public sealed record DeleteDepartmentCommand(
    string PublicId,
    string DeletedBy
) : IRequest<DeleteDepartmentResponse>;
