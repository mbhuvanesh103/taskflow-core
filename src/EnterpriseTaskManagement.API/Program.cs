using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

using EnterpriseTaskManagement.API.Authentication;
using EnterpriseTaskManagement.API.Middleware;
using EnterpriseTaskManagement.Application;
using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Infrastructure;
using EnterpriseTaskManagement.Infrastructure.Authentication;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Configuration validation. JwtSettings.Validate() fails fast with an
// actionable message when the secret is missing or shorter than 32 bytes. The
// secret itself is supplied by User Secrets or the Jwt__SecretKey environment
// variable and is never committed.
// ---------------------------------------------------------------------------
var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>() ?? new JwtSettings();

jwtSettings.Validate();

builder.Services.AddControllers(options =>
{
    // Commands carry server-owned values - the public id taken from the route and
    // the caller identity taken from the validated JWT - that clients never send.
    // MVC's implicit [Required] for non-nullable reference types would reject
    // those bodies before the controller can populate them. Request shape is
    // still enforced by FluentValidation in the MediatR pipeline.
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
})
.AddJsonOptions(options =>
{
    // Role is the only enum in a request body. Accept its name ("Admin") rather
    // than a magic integer, and reject integers so a client cannot smuggle in an
    // undefined value that the role policies would not recognise.
    options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false));
});
builder.Services.AddProblemDetails();

// ---------------------------------------------------------------------------
// Brute-force resistance for the credential endpoint. A fixed window per
// remote IP keeps repeated login attempts from becoming an offline password
// oracle. Built-in ASP.NET Core rate limiting — no third-party dependency.
// ---------------------------------------------------------------------------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, _) =>
    {
        context.HttpContext.Response.ContentType = "application/problem+json";

        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many requests.",
            Detail = "Too many sign-in attempts from your address. Wait a moment and try again.",
            Instance = context.HttpContext.Request.Path,
        });
    };

    options.AddPolicy<string>(LoginRateLimiter.PolicyName, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Exposes the authenticated caller to infrastructure services (audit stamping)
// without coupling the persistence layer to ASP.NET Core.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = JwtTokenValidation.CreateParameters(jwtSettings);

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                // Return a problem-details body instead of an empty 401.
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/problem+json";

                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Authentication required.",
                    Detail = "A valid bearer token is required for this request.",
                    Instance = context.Request.Path,
                });
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/problem+json";

                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Access denied.",
                    Detail = "Your role does not allow this operation.",
                    Instance = context.Request.Path,
                });
            },
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("ManagerOrAdmin", policy => policy.RequireRole("Manager", "Admin"));
});

// Development origins cover Vite's fallback ports (5173-5176 on both hosts).
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TaskFlow Core API",
        Version = "v1",
        Description = "Authentication, users and departments for TaskFlow Core.",
    });

    // Infers a bearer security scheme from the registered JwtBearer handler so
    // the Swagger UI "Authorize" button accepts the token from /api/Auth/login.
    options.InferSecuritySchemes();
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous();

app.Run();
