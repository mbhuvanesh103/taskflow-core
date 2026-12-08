using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Users.Commands.CreateUser;

public sealed class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(command => command.FirstName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(command => command.LastName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(command => command.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(command => command.EmployeeCode)
            .NotEmpty()
            .Matches("^EMP[0-9]{6}$")
            .WithMessage("Employee code must follow the format EMP followed by 6 digits.");

        RuleFor(command => command.DepartmentId)
            .NotEmpty();

        RuleFor(command => command.Role)
            .IsInEnum()
            .When(command => command.Role.HasValue);

        RuleFor(command => command.Password)
            .MinimumLength(8)
            .WithMessage("Password must be at least 8 characters when supplied.")
            .When(command => !string.IsNullOrWhiteSpace(command.Password));

        RuleFor(command => command.Caller)
            .NotNull()
            .WithMessage("The caller identity is required.");
    }
}
