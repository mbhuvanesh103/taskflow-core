using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Notifications.Queries.GetNotifications;

public sealed class GetNotificationsValidator : AbstractValidator<GetNotificationsQuery>
{
    public GetNotificationsValidator()
    {
        RuleFor(query => query.Caller)
            .NotNull();
    }
}
