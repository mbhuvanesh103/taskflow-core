using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Departments.Queries.GetAllDepartments;

public sealed class GetAllDepartmentsValidator : AbstractValidator<GetAllDepartmentsQuery>
{
    public GetAllDepartmentsValidator()
    {
        RuleFor(query => query.Search)
            .MaximumLength(100)
            .WithMessage("Search text cannot exceed 100 characters.");
    }
}
