namespace EnterpriseTaskManagement.API.Middleware;

/// <summary>
/// Sets hardening headers on every response. The API serves JSON only, so a
/// strict content-type policy, frame denial and a no-referrer policy cost
/// nothing and remove a class of browser-side misuse (MIME sniffing, clickjacking,
/// referrer leakage of logged-in URLs).
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            IHeaderDictionary headers = context.Response.Headers;

            // Never trust a browser's content-type guessing: JSON bodies stay JSON.
            headers["X-Content-Type-Options"] = "nosniff";

            // The API is never a clickjacking target; deny embedding everywhere.
            headers["X-Frame-Options"] = "DENY";
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";

            // Logged-in API URLs carry no information for third parties.
            headers["Referrer-Policy"] = "no-referrer";

            // Conditional caching of responses carrying an access token is never
            // acceptable: every response is ephemeral.
            headers["Cache-Control"] = "no-store";

            return Task.CompletedTask;
        });

        await _next(context);
    }
}
