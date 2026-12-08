using System.Security.Claims;
using System.Text;

using EnterpriseTaskManagement.Application.Interfaces.Authentication;
using EnterpriseTaskManagement.Domain.Entities.Users;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

/// <summary>
/// Issues HMAC-SHA256 signed JWT access tokens from <see cref="JwtSettings"/>.
/// Claims are limited to subject, public id, email, name and exactly one
/// standard ASP.NET Core role claim (<see cref="ClaimTypes.Role"/>) taken from
/// the user's Domain role, so [Authorize(Roles = "...")] works natively.
/// </summary>
public sealed class JwtTokenService : IJwtTokenService
{
    /// <summary>Claim carrying the user's externally shareable identifier.</summary>
    public const string PublicIdClaimType = "publicId";

    /// <summary>
    /// Standard JWT display-name claim. The bearer handler is configured with
    /// this same value as <c>NameClaimType</c> so <c>User.Identity.Name</c> is
    /// populated; the default inbound map does not translate <c>name</c>.
    /// </summary>
    public const string NameClaimType = "name";

    private readonly JwtSettings _settings;
    private readonly SigningCredentials _credentials;

    public JwtTokenService(IOptions<JwtSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings.Value;

        byte[] key = Encoding.UTF8.GetBytes(_settings.SecretKey);
        if (key.Length < JwtSettings.MinimumSecretKeyBytes)
        {
            throw new InvalidOperationException(
                "Jwt:SecretKey must be at least 32 bytes. Provide it via User Secrets or the " +
                "Jwt__SecretKey environment variable; it is never stored in the repository.");
        }

        _credentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256);
    }

    public AccessToken CreateAccessToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        DateTimeOffset issuedAt = DateTimeOffset.UtcNow;
        DateTimeOffset expiresAt = issuedAt.AddMinutes(_settings.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.PublicId.ToString("N")),
            new(PublicIdClaimType, user.PublicId.ToString("N")),
            new(JwtRegisteredClaimNames.Email, user.Email.Value),
            new(NameClaimType, user.Name.Full),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            Subject = new ClaimsIdentity(claims),
            NotBefore = issuedAt.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            IssuedAt = issuedAt.UtcDateTime,
            SigningCredentials = _credentials,
        };

        string value = new JsonWebTokenHandler().CreateToken(descriptor);

        return new AccessToken(value, expiresAt);
    }

    /// <summary>Registered claim names used by this service.</summary>
    private static class JwtRegisteredClaimNames
    {
        internal const string Sub = "sub";
        internal const string Email = "email";
        internal const string Jti = "jti";
    }
}
