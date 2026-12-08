using System.Security.Claims;

using EnterpriseTaskManagement.Application.Interfaces.Authentication;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;
using EnterpriseTaskManagement.Infrastructure.Authentication;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EnterpriseTaskManagement.Tests.Authentication;

/// <summary>
/// Guards the claim mapping used by the real JwtBearer configuration. The token
/// carries the standard short <c>name</c> claim; the default inbound claim map
/// does not translate it to <see cref="ClaimTypes.Name"/>, so validation must
/// explicitly use <c>name</c> as the identity's name claim.
/// </summary>
public sealed class JwtTokenValidationTests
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

    [Fact]
    public async Task CreateParameters_MapsNameClaimToIdentityName()
    {
        var service = new JwtTokenService(Options.Create(Settings()));
        AccessToken token = service.CreateAccessToken(CreateUser());

        TokenValidationParameters parameters = JwtTokenValidation.CreateParameters(Settings());

        Assert.Equal(JwtTokenService.NameClaimType, parameters.NameClaimType);
        Assert.Equal(ClaimTypes.Role, parameters.RoleClaimType);
        Assert.Contains(SecurityAlgorithms.HmacSha256, parameters.ValidAlgorithms);

        TokenValidationResult result =
            await new JsonWebTokenHandler().ValidateTokenAsync(token.Value, parameters);

        Assert.True(result.IsValid);
        Assert.NotNull(result.ClaimsIdentity);
        Assert.Equal("Ada Lovelace", result.ClaimsIdentity.Name);
        Assert.Equal("Admin", result.ClaimsIdentity.FindFirst(ClaimTypes.Role)?.Value);
    }

    [Fact]
    public void CreateParameters_EnforcesLifetimeAndSignature()
    {
        TokenValidationParameters parameters = JwtTokenValidation.CreateParameters(Settings());

        Assert.True(parameters.ValidateLifetime);
        Assert.True(parameters.RequireExpirationTime);
        Assert.True(parameters.RequireSignedTokens);
        Assert.True(parameters.ValidateIssuerSigningKey);
        Assert.Equal(TimeSpan.FromSeconds(30), parameters.ClockSkew);
    }
}
