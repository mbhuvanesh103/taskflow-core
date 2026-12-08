using EnterpriseTaskManagement.Domain.Entities.Projects;

using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;

public sealed class UpdateProjectValidator : AbstractValidator<UpdateProjectCommand>
{
    public UpdateProjectValidator()
    {
        RuleFor(command => command.PublicId)
            .NotEmpty();

        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(Project.MaxNameLength);

        RuleFor(command => command.Code)
            .NotEmpty()
            .MaximumLength(Project.MaxCodeLength)
            .Matches("^[A-Za-z][A-Za-z0-9-]{1,19}$")
            .WithMessage("Project code must start with a letter and contain only letters, digits or hyphens.");

        RuleFor(command => command.DepartmentId)
            .NotEmpty();

        RuleFor(command => command.ManagerId)
            .NotEmpty()
            .When(command => command.Caller is { IsAdmin: true })
            .WithMessage("A manager is required.");

        RuleFor(command => command.Description)
            .MaximumLength(Project.MaxDescriptionLength)
            .When(command => command.Description is not null);

        RuleFor(command => command.Status)
            .NotEmpty()
            .Must(BeAKnownStatus)
            .WithMessage("Project status must be one of Planned, Active, OnHold, Completed or Cancelled.");

        RuleFor(command => command.Caller)
            .NotNull();
    }

    private static bool BeAKnownStatus(string? value) =>
        Enum.TryParse<ProjectStatus>(value, ignoreCase: true, out ProjectStatus status)
        && Enum.IsDefined(status);
}
