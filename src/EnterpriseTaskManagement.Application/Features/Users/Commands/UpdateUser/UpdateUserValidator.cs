using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Users.Commands.UpdateUser;

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.PublicId)
            .NotEmpty();

        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.EmployeeCode)
            .NotEmpty()
            .Matches("^EMP[0-9]{6}$")
            .WithMessage("Employee code must follow the format EMP followed by 6 digits.")
            .When(x => x.EmployeeCode is not null);

        RuleFor(x => x.DepartmentId)
            .NotEmpty();

        RuleFor(x => x.Role)
            .IsInEnum()
            .When(x => x.Role.HasValue);

        RuleFor(x => x.Caller)
            .NotNull()
            .WithMessage("The caller identity is required.");
    }
}
