namespace EnterpriseTaskManagement.API.Middleware;

/// <summary>
/// Constants for the login rate-limit policy. The policy is registered in
/// <c>Program.cs</c> and applied to the credential endpoint with
/// <c>[EnableRateLimiting]</c>; sharing the name from one place keeps the
/// registration and the annotation from drifting apart.
/// </summary>
public static class LoginRateLimiter
{
    /// <summary>Rate-limit policy applied to <c>POST /api/Auth/login</c>.</summary>
    public const string PolicyName = "login";
}
