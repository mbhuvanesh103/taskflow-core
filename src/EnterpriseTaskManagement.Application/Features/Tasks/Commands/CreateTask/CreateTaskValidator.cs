using EnterpriseTaskManagement.Domain.Entities.Tasks;

using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Commands.CreateTask;

public sealed class CreateTaskValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty()
            .MaximumLength(TaskItem.MaxTitleLength);

        RuleFor(command => command.ProjectId)
            .NotEmpty();

        RuleFor(command => command.Description)
            .MaximumLength(TaskItem.MaxDescriptionLength)
            .When(command => command.Description is not null);

        RuleFor(command => command.Priority)
            .NotEmpty()
            .Must(BeAKnownPriority)
            .WithMessage("Task priority must be one of Low, Medium, High or Critical.");

        RuleFor(command => command.Caller)
            .NotNull();
    }

    private static bool BeAKnownPriority(string? value) =>
        Enum.TryParse<TaskPriority>(value, ignoreCase: true, out TaskPriority priority)
        && Enum.IsDefined(priority);
}
