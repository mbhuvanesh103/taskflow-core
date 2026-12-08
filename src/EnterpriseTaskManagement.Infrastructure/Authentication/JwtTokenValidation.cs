using System.Security.Claims;
using System.Text;

using Microsoft.IdentityModel.Tokens;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

/// <summary>
/// Single source of truth for bearer-token validation. Keeping this next to
/// <see cref="JwtTokenService"/> means the claim types used when issuing a token
/// and when reading it back cannot drift apart.
/// </summary>
public static class JwtTokenValidation
{
    public static TokenValidationParameters CreateParameters(JwtSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();

        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,
            ValidateAudience = true,
            ValidAudience = settings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecretKey)),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30),

            // The token carries the standard short "name" claim. The default
            // inbound map does not translate it to ClaimTypes.Name, so point
            // the identity at the actual claim type used by the issuer.
            NameClaimType = JwtTokenService.NameClaimType,
            RoleClaimType = ClaimTypes.Role,
        };
    }
}
