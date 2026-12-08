using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.AssignTask;

public sealed class AssignTaskValidator : AbstractValidator<AssignTaskCommand>
{
    public AssignTaskValidator()
    {
        RuleFor(command => command.PublicId)
            .NotEmpty();

        RuleFor(command => command.Caller)
            .NotNull();
    }
}
