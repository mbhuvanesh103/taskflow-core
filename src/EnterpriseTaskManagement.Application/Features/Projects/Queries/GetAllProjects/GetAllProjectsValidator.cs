using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.GetAllProjects;

public sealed class GetAllProjectsValidator : AbstractValidator<GetAllProjectsQuery>
{
    public GetAllProjectsValidator()
    {
        RuleFor(query => query.Search)
            .MaximumLength(100)
            .WithMessage("Search text cannot exceed 100 characters.");
    }
}
