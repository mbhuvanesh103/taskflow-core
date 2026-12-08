using EnterpriseTaskManagement.Domain.Entities.Tasks;

using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.ChangeTaskStatus;

public sealed class ChangeTaskStatusValidator : AbstractValidator<ChangeTaskStatusCommand>
{
    public ChangeTaskStatusValidator()
    {
        RuleFor(command => command.PublicId)
            .NotEmpty();

        RuleFor(command => command.Status)
            .NotEmpty()
            .Must(BeAKnownStatus)
            .WithMessage("Task status must be one of Todo, InProgress, Review, Completed or Blocked.");

        RuleFor(command => command.Caller)
            .NotNull();
    }

    private static bool BeAKnownStatus(string? value) =>
        Enum.TryParse<TaskItemStatus>(value, ignoreCase: true, out TaskItemStatus status)
        && Enum.IsDefined(status);
}
