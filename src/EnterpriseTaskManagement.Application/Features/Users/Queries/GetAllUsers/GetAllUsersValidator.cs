using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Users.Queries.GetAllUsers;

public sealed class GetAllUsersValidator : AbstractValidator<GetAllUsersQuery>
{
    public GetAllUsersValidator()
    {
        RuleFor(query => query.Search)
            .MaximumLength(100)
            .WithMessage("Search text cannot exceed 100 characters.");

        RuleFor(query => query.Role)
            .IsInEnum()
            .When(query => query.Role.HasValue);
    }
}
