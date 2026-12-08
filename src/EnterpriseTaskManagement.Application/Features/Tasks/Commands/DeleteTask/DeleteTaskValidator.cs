using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.DeleteTask;

public sealed class DeleteTaskValidator : AbstractValidator<DeleteTaskCommand>
{
    public DeleteTaskValidator()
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
