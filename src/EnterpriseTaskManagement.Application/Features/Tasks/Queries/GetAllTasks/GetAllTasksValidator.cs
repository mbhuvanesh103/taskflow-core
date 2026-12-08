using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetAllTasks;

public sealed class GetAllTasksValidator : AbstractValidator<GetAllTasksQuery>
{
    public GetAllTasksValidator()
    {
        RuleFor(query => query.Search)
            .MaximumLength(100)
            .WithMessage("Search text cannot exceed 100 characters.");

        RuleFor(query => query.Caller)
            .NotNull();
    }
}
