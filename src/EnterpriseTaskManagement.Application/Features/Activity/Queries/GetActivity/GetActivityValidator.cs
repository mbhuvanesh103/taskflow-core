using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Activity.Queries.GetActivity;

public sealed class GetActivityValidator : AbstractValidator<GetActivityQuery>
{
    private static readonly HashSet<string> EntityTypes = new(StringComparer.Ordinal)
    {
        "user",
        "department",
        "project",
        "task",
    };

    public GetActivityValidator()
    {
        RuleFor(query => query.Caller)
            .NotNull();

        RuleFor(query => query.EntityType)
            .Must(entityType => entityType is null
                || EntityTypes.Contains(entityType.Trim().ToLowerInvariant()))
            .WithMessage("Entity type must be one of: user, department, project, task.");

        RuleFor(query => query.Limit)
            .InclusiveBetween(1, 100)
            .When(query => query.Limit is not null)
            .WithMessage("Limit must be between 1 and 100.");
    }
}
