using System.Security.Claims;
using System.Text;

using EnterpriseTaskManagement.Application.Interfaces.Authentication;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;
using EnterpriseTaskManagement.Infrastructure.Authentication;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EnterpriseTaskManagement.Tests.Authentication;

public sealed class JwtTokenServiceTests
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

    private static User CreateUser(UserRole role = UserRole.Manager) =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Ada", "Lovelace"),
            Email.Create("ada@example.com"),
            EmployeeCode.Create("EMP000123"),
            Guid.NewGuid(),
            isActive: true,
            role,
            passwordHash: "stored-hash");

    [Fact]
    public async Task CreateAccessToken_IssuesValidSignedToken()
    {
        var service = new JwtTokenService(Options.Create(Settings()));
        User user = CreateUser();

        AccessToken token = service.CreateAccessToken(user);

        var validation = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(5),
        };

        TokenValidationResult result =
            await new JsonWebTokenHandler().ValidateTokenAsync(token.Value, validation);

        Assert.True(result.IsValid);
        Assert.NotNull(result.ClaimsIdentity);

        var principal = new ClaimsPrincipal(result.ClaimsIdentity);

        Assert.Equal("Manager", principal.FindFirst(ClaimTypes.Role)?.Value);
        Assert.Equal(user.PublicId.ToString("N"), principal.FindFirst(JwtTokenService.PublicIdClaimType)?.Value);
        Assert.Equal("ada@example.com", principal.FindFirst(JwtRegisteredClaimNames.Email)?.Value);
        Assert.Equal("Ada Lovelace", principal.FindFirst(JwtRegisteredClaimNames.Name)?.Value);
        Assert.Equal(user.PublicId.ToString("N"), principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
    }

    [Fact]
    public void CreateAccessToken_UsesConfiguredLifetime()
    {
        var service = new JwtTokenService(Options.Create(Settings()));

        AccessToken token = service.CreateAccessToken(CreateUser());

        TimeSpan lifetime = token.ExpiresAtUtc - DateTimeOffset.UtcNow;

        Assert.InRange(lifetime.TotalMinutes, 14.0, 15.1);
    }

    [Theory]
    [InlineData(UserRole.Employee)]
    [InlineData(UserRole.Manager)]
    [InlineData(UserRole.Admin)]
    public void CreateAccessToken_CarriesRoleClaim(UserRole role)
    {
        var service = new JwtTokenService(Options.Create(Settings()));

        AccessToken token = service.CreateAccessToken(CreateUser(role));

        var jwt = new JsonWebToken(token.Value);

        Assert.Equal(role.ToString(), jwt.Claims.Single(c => c.Type == ClaimTypes.Role).Value);
    }

    [Fact]
    public void Constructor_RejectsWeakSecret()
    {
        var settings = Settings();
        settings.SecretKey = "too-short";

        Assert.Throws<InvalidOperationException>(
            () => new JwtTokenService(Options.Create(settings)));
    }

    [Fact]
    public void CreateAccessToken_NeverEmbedsPasswordHash()
    {
        var service = new JwtTokenService(Options.Create(Settings()));

        AccessToken token = service.CreateAccessToken(CreateUser());

        Assert.DoesNotContain("stored-hash", token.Value, StringComparison.Ordinal);
    }
}
