using System.Security.Claims;

using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Infrastructure.Authentication;

namespace EnterpriseTaskManagement.API.Authentication;

/// <summary>
/// Resolves the authenticated caller from the current HTTP request. The
/// principal has already been validated by the JWT bearer handler, so these
/// claims are trustworthy. This type is intentionally tolerant: unauthenticated
/// or malformed principals yield <c>null</c> values instead of throwing.
/// </summary>
public sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        ArgumentNullException.ThrowIfNull(httpContextAccessor);
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public Guid? PublicId
    {
        get
        {
            string? raw =
                Principal?.FindFirst(JwtTokenService.PublicIdClaimType)?.Value
                ?? Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? Principal?.FindFirst("sub")?.Value;

            return Guid.TryParse(raw, out Guid publicId) && publicId != Guid.Empty
                ? publicId
                : null;
        }
    }

    public string? Name =>
        Principal?.Identity?.Name
        ?? Principal?.FindFirst(JwtTokenService.NameClaimType)?.Value;
}
