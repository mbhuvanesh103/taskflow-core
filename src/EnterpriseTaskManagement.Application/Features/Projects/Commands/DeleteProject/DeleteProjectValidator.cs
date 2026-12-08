using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;

public sealed class DeleteProjectValidator : AbstractValidator<DeleteProjectCommand>
{
    public DeleteProjectValidator()
    {
        RuleFor(command => command.PublicId)
            .NotEmpty();

        RuleFor(command => command.DeletedBy)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(command => command.Caller)
            .NotNull();
    }
}
