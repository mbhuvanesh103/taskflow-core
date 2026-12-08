using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Domain.Exceptions;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using DomainNotFoundException = EnterpriseTaskManagement.Domain.Exceptions.NotFoundException;
using DomainValidationException = EnterpriseTaskManagement.Domain.Exceptions.ValidationException;
using ApplicationNotFoundException = EnterpriseTaskManagement.Application.Common.Exceptions.NotFoundException;
using ApplicationValidationException = EnterpriseTaskManagement.Application.Common.Exceptions.ValidationException;

namespace EnterpriseTaskManagement.API.Middleware;

/// <summary>
/// Translates Application/Domain exceptions into RFC 7807 problem details with
/// the status codes the frontend already understands (400, 401, 403, 404, 409,
/// 500). Domain and persistence details are never leaked to the client.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            await WriteProblemAsync(context, exception);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        (int status, string title, string detail, IDictionary<string, string[]>? errors) = exception switch
        {
            ApplicationValidationException validation => (
                StatusCodes.Status400BadRequest,
                "One or more validation errors occurred.",
                "The request could not be validated.",
                validation.Errors),

            DomainValidationException domainValidation => (
                StatusCodes.Status400BadRequest,
                "The request is invalid.",
                domainValidation.Message,
                null),

            DomainException domain => (
                StatusCodes.Status400BadRequest,
                "The request is invalid.",
                domain.Message,
                null),

            BusinessRuleException businessRule => (
                StatusCodes.Status400BadRequest,
                "The request is invalid.",
                businessRule.Message,
                null),

            AuthenticationFailedException authentication => (
                StatusCodes.Status401Unauthorized,
                "Authentication failed.",
                authentication.Message,
                null),

            ForbiddenAccessException forbidden => (
                StatusCodes.Status403Forbidden,
                "Access denied.",
                forbidden.Message,
                null),

            ApplicationNotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Resource not found.",
                notFound.Message,
                null),

            DomainNotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Resource not found.",
                notFound.Message,
                null),

            ConflictException conflict => (
                StatusCodes.Status409Conflict,
                "Conflict.",
                conflict.Message,
                null),

            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Conflict.",
                "The record changed since it was loaded. Refresh and try again.",
                null),

            DbUpdateException => (
                StatusCodes.Status409Conflict,
                "Conflict.",
                "The change conflicts with existing data.",
                null),

            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred.",
                "The server could not complete the request.",
                null),
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogInformation(exception, "Request rejected with {Status} for {Method} {Path}", status, context.Request.Method, context.Request.Path);
        }

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
        };

        problem.Extensions["traceId"] = context.TraceIdentifier;

        if (errors is { Count: > 0 })
        {
            problem.Extensions["errors"] = errors;
        }

        await context.Response.WriteAsJsonAsync(problem);
    }
}
