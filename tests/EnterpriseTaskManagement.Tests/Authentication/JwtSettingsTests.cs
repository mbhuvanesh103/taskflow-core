using EnterpriseTaskManagement.Infrastructure.Authentication;

namespace EnterpriseTaskManagement.Tests.Authentication;

public sealed class JwtSettingsTests
{
    private static JwtSettings ValidSettings() => new()
    {
        Issuer = "taskflow-tests",
        Audience = "taskflow-tests",
        SecretKey = new string('s', 64),
        ExpirationMinutes = 30,
    };

    [Fact]
    public void Validate_AcceptsCompleteConfiguration()
    {
        ValidSettings().Validate();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_RejectsMissingIssuer(string issuer)
    {
        JwtSettings settings = ValidSettings();
        settings.Issuer = issuer;

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(settings.Validate);

        Assert.Contains("Issuer", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_RejectsMissingAudience(string audience)
    {
        JwtSettings settings = ValidSettings();
        settings.Audience = audience;

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(settings.Validate);

        Assert.Contains("Audience", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_RejectsMissingSecret(string secret)
    {
        JwtSettings settings = ValidSettings();
        settings.SecretKey = secret;

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(settings.Validate);

        Assert.Contains("SecretKey", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("1234567890123456789012345678901")] // 31 bytes
    public void Validate_RejectsWeakSecret(string secret)
    {
        JwtSettings settings = ValidSettings();
        settings.SecretKey = secret;

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(settings.Validate);

        Assert.Contains("32 bytes", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_DoesNotLeakSecretValue()
    {
        JwtSettings settings = ValidSettings();
        settings.SecretKey = "too-short-secret";

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(settings.Validate);

        Assert.DoesNotContain("too-short-secret", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1441)]
    public void Validate_RejectsInvalidExpiration(int minutes)
    {
        JwtSettings settings = ValidSettings();
        settings.ExpirationMinutes = minutes;

        Assert.Throws<InvalidOperationException>(settings.Validate);
    }
}
