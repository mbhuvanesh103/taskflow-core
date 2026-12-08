using System.Security.Claims;

using EnterpriseTaskManagement.API.Authentication;
using EnterpriseTaskManagement.Application.Interfaces.Authentication;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;
using EnterpriseTaskManagement.Infrastructure.Authentication;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EnterpriseTaskManagement.Tests.Authentication;

/// <summary>
/// Verifies the bridge between a validated bearer token and the audit identity
/// used by the persistence layer.
/// </summary>
public sealed class HttpContextCurrentUserTests
{
    private const string Issuer = "taskflow-tests";
    private const string Audience = "taskflow-tests";
    private static readonly string Secret = new('k', 64);

    private static JwtSettings Settings() => new()
    {
        Issuer = Issuer,
        Audience = Audience,
        SecretKey = Secret,
        ExpirationMinutes = 15,
    };

    private static User CreateUser() =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Ada", "Lovelace"),
            Email.Create("ada@example.com"),
            EmployeeCode.Create("EMP000123"),
            Guid.NewGuid(),
            isActive: true,
            role: UserRole.Admin,
            passwordHash: "stored-hash");

    private static async Task<ClaimsPrincipal> CreatePrincipalAsync(User user)
    {
        var service = new JwtTokenService(Options.Create(Settings()));
        AccessToken token = service.CreateAccessToken(user);

        TokenValidationResult result = await new JsonWebTokenHandler()
            .ValidateTokenAsync(token.Value, JwtTokenValidation.CreateParameters(Settings()));

        Assert.True(result.IsValid);
        Assert.NotNull(result.ClaimsIdentity);

        return new ClaimsPrincipal(result.ClaimsIdentity);
    }

    [Fact]
    public async Task CurrentUser_ReadsAuthenticatedNameAndPublicId()
    {
        User user = CreateUser();
        ClaimsPrincipal principal = await CreatePrincipalAsync(user);

        var context = new DefaultHttpContext { User = principal };
        var currentUser = new HttpContextCurrentUser(
            new HttpContextAccessor { HttpContext = context });

        Assert.Equal("Ada Lovelace", currentUser.Name);
        Assert.Equal(user.PublicId, currentUser.PublicId);
    }

    [Fact]
    public void CurrentUser_ReturnsNullWhenAnonymous()
    {
        var currentUser = new HttpContextCurrentUser(
            new HttpContextAccessor { HttpContext = new DefaultHttpContext() });

        Assert.Null(currentUser.Name);
        Assert.Null(currentUser.PublicId);
    }
}
