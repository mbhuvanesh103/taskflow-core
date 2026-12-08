using System.ComponentModel.DataAnnotations;
using System.Text;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

/// <summary>
/// Strongly typed JWT options bound from the <c>Jwt</c> configuration section.
/// Issuer, Audience and ExpirationMinutes are non-secret and may live in
/// appsettings; <see cref="SecretKey"/> must come from User Secrets, an
/// environment variable (<c>Jwt__SecretKey</c>) or a vault, and is never
/// committed to the repository.
/// </summary>
public sealed class JwtSettings
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Jwt";

    /// <summary>Minimum key length in bytes required for HMAC-SHA256 signing.</summary>
    public const int MinimumSecretKeyBytes = 32;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>Symmetric signing key. Secret — supplied by configuration only.</summary>
    [Required]
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Access-token lifetime in minutes.</summary>
    [Range(1, 1440)]
    public int ExpirationMinutes { get; set; } = 60;

    /// <summary>
    /// Fails fast with an actionable message when the configuration is missing
    /// or unsafe. The secret value itself is never included in the message.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer))
        {
            throw new InvalidOperationException(
                "Jwt:Issuer is required. Configure it in appsettings.json or Jwt__Issuer.");
        }

        if (string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException(
                "Jwt:Audience is required. Configure it in appsettings.json or Jwt__Audience.");
        }

        if (string.IsNullOrWhiteSpace(SecretKey))
        {
            throw new InvalidOperationException(
                "Jwt:SecretKey is not configured. Set it with `dotnet user-secrets set \"Jwt:SecretKey\" \"<value>\"` " +
                "or the Jwt__SecretKey environment variable. It is never stored in the repository.");
        }

        if (Encoding.UTF8.GetByteCount(SecretKey) < MinimumSecretKeyBytes)
        {
            throw new InvalidOperationException(
                $"Jwt:SecretKey must be at least {MinimumSecretKeyBytes} bytes long. " +
                "Provide a stronger value through User Secrets or Jwt__SecretKey.");
        }

        if (ExpirationMinutes is < 1 or > 1440)
        {
            throw new InvalidOperationException(
                "Jwt:ExpirationMinutes must be between 1 and 1440 minutes.");
        }
    }
}
