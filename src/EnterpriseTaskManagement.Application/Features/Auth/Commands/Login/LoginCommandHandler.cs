using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Interfaces.Authentication;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.Exceptions;
using EnterpriseTaskManagement.Domain.ValueObjects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Commands.Login;

/// <summary>
/// Login use case: normalize the email through the Domain value object, load the
/// aggregate through <see cref="IUserRepository"/>, verify the stored hash with
/// <see cref="IPasswordHasher"/>, then issue a token via
/// <see cref="IJwtTokenService"/>. No DbContext, no SQL, no hashing algorithm
/// and no token library are visible here. Every rejection path throws the same
/// <see cref="AuthenticationFailedException"/>.
/// </summary>
public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    /// <summary>
    /// A syntactically valid stored hash whose password nobody knows. Verifying
    /// the submitted password against it on the unknown-account path costs the
    /// same 210,000 PBKDF2 iterations as verifying a real account, so response
    /// timing cannot reveal whether an email address exists.
    /// </summary>
    private const string UnknownAccountHash =
        "PBKDF2-SHA256.210000.ITpoTxz5ezUUiJNaE5xfQg==.S6jKIFI/NtifeGw/VcjUIyO5rOuKz8v7vBznK6pqyOs=";

    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _tokenService;

    public LoginCommandHandler(
        IUserRepository users,
        IPasswordHasher passwordHasher,
        IJwtTokenService tokenService)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        Email email;
        try
        {
            email = Email.Create(request.Email);
        }
        catch (Exception exception) when (exception is ArgumentException or DomainException)
        {
            // A malformed email must not be distinguishable from a wrong password.
            throw new AuthenticationFailedException();
        }

        User? user = await _users.GetByEmailAsync(email, cancellationToken);

        // Unknown account and provisioned-without-password account: burn one
        // PBKDF2 verification so these fail as slowly as a real wrong-password
        // check (the result is always false and is deliberately not inspected).
        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            _passwordHasher.Verify(request.Password, UnknownAccountHash);
            throw new AuthenticationFailedException();
        }

        // Wrong password, deactivated account and soft-deleted account are all
        // the same failure as the paths above.
        if (!_passwordHasher.Verify(request.Password, user.PasswordHash)
            || !user.IsActive
            || user.IsDeleted)
        {
            throw new AuthenticationFailedException();
        }

        AccessToken token = _tokenService.CreateAccessToken(user);

        return new LoginResponse(
            token.Value,
            token.ExpiresAtUtc,
            user.PublicId,
            user.Name.Full,
            user.Email.Value,
            user.Role.ToString());
    }
}
