using FluentValidation;

using EnterpriseTaskManagement.Domain.Entities.Departments;

namespace EnterpriseTaskManagement.Application.Features.Departments.Commands.UpdateDepartment;

public sealed class UpdateDepartmentValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentValidator()
    {
        RuleFor(command => command.PublicId)
            .NotEmpty();

        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(Department.MaxNameLength);

        RuleFor(command => command.Code)
            .NotEmpty()
            .MaximumLength(Department.MaxCodeLength)
            .Matches("^[A-Za-z][A-Za-z0-9-]{1,19}$")
            .WithMessage("Department code must start with a letter and contain only letters, digits or hyphens.");

        RuleFor(command => command.Description)
            .MaximumLength(Department.MaxDescriptionLength)
            .When(command => command.Description is not null);
    }
}
