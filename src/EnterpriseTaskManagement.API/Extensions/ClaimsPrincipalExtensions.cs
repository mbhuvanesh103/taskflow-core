using System.Security.Claims;

using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Infrastructure.Authentication;

namespace EnterpriseTaskManagement.API.Extensions;

/// <summary>
/// Builds the server-side caller identity from the validated JWT. The role and
/// public id are never read from a request body, so a client cannot escalate
/// its privileges by editing a payload.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    public static CallerContext ToCallerContext(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        string? rawPublicId =
            principal.FindFirst(JwtTokenService.PublicIdClaimType)?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value;

        if (!Guid.TryParse(rawPublicId, out Guid publicId) || publicId == Guid.Empty)
        {
            throw new ForbiddenAccessException(
                "The access token does not carry a valid user identifier.");
        }

        string? rawRole = principal.FindFirst(ClaimTypes.Role)?.Value;

        if (!Enum.TryParse(rawRole, ignoreCase: true, out UserRole role) || !Enum.IsDefined(role))
        {
            throw new ForbiddenAccessException(
                "The access token does not carry a recognised role.");
        }

        return new CallerContext(publicId, role);
    }

    /// <summary>
    /// Value recorded in audit columns for the current caller. The display name
    /// is preferred because it is human-readable; the stable public id is the
    /// fallback when a token carries no name. Only an unauthenticated context
    /// (which should never reach an authorized action) falls back to
    /// <c>system</c>.
    /// </summary>
    public static string GetAuditName(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        string? name =
            principal.Identity?.Name
            ?? principal.FindFirst(JwtTokenService.NameClaimType)?.Value;

        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        string? rawPublicId =
            principal.FindFirst(JwtTokenService.PublicIdClaimType)?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value;

        return Guid.TryParse(rawPublicId, out Guid publicId) && publicId != Guid.Empty
            ? publicId.ToString("N")
            : "system";
    }
}
