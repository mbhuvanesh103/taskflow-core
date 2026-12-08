using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Departments.Queries.GetAllDepartments;

/// <summary>
/// Lists departments for the directory. <paramref name="Search"/> matches name
/// or description; <paramref name="IsActive"/> narrows by status. Every filter
/// is applied by the server.
/// </summary>
public sealed record GetAllDepartmentsQuery(
    string? Search = null,
    bool? IsActive = null
) : IRequest<GetAllDepartmentsResponse>;
