using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Departments.Commands.DeleteDepartment;

public sealed class DeleteDepartmentValidator : AbstractValidator<DeleteDepartmentCommand>
{
    public DeleteDepartmentValidator()
    {
        RuleFor(command => command.PublicId)
            .NotEmpty();

        RuleFor(command => command.DeletedBy)
            .NotEmpty()
            .MaximumLength(100);
    }
}
