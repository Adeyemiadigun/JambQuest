using System.Text.Json;
using JamQuest.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace JamQuest.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Request aborted by client: {Method} {Path}", context.Request.Method, context.Request.Path);
            if (!context.Response.HasStarted)
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        if (context.Response.HasStarted)
        {
            _logger.LogWarning(ex, "Response already started; unable to write ProblemDetails for {Method} {Path}",
                context.Request.Method, context.Request.Path);
            return;
        }

        if (ex is DomainValidationException validationEx)
        {
            _logger.LogWarning("Validation failed for {Method} {Path}: {ErrorCount} field(s)",
                context.Request.Method, context.Request.Path, validationEx.Errors.Count);

            var validationProblem = new ValidationProblemDetails(
                validationEx.Errors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value))
            {
                Type = "https://jamquest.app/problems/validation-error",
                Title = "One or more validation errors occurred.",
                Status = StatusCodes.Status400BadRequest,
                Instance = context.Request.Path
            };
            validationProblem.Extensions["traceId"] = context.TraceIdentifier;

            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(
                validationProblem,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
            return;
        }

        var (statusCode, type, title, detail) = ex switch
        {
            EntityNotFoundException => (
                StatusCodes.Status404NotFound,
                "https://jamquest.app/problems/not-found",
                "Not found",
                ex.Message),
            BusinessRuleViolationException => (
                StatusCodes.Status400BadRequest,
                "https://jamquest.app/problems/business-rule-violation",
                "Bad request",
                ex.Message),
            JsonException => (
                StatusCodes.Status400BadRequest,
                "https://jamquest.app/problems/invalid-json",
                "Invalid JSON payload",
                "The JSON payload is malformed or does not match the expected schema."),
            AuthenticationException => (
                StatusCodes.Status401Unauthorized,
                "https://jamquest.app/problems/unauthorized",
                "Unauthorized",
                ex.Message),
            ForbiddenException => (
                StatusCodes.Status403Forbidden,
                "https://jamquest.app/problems/forbidden",
                "Forbidden",
                ex.Message),
            ConflictException => (
                StatusCodes.Status409Conflict,
                "https://jamquest.app/problems/conflict",
                "Conflict",
                ex.Message),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "https://jamquest.app/problems/concurrency-conflict",
                "Concurrency conflict",
                "The resource was modified concurrently. Please retry your request."),
            DbUpdateException dbEx when dbEx.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } => (
                StatusCodes.Status409Conflict,
                "https://jamquest.app/problems/unique-conflict",
                "Conflict",
                "A conflicting record already exists."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "https://jamquest.app/problems/internal-error",
                "An unexpected error occurred",
                "An unexpected error occurred. Please try again later.")
        };

        if (statusCode >= 500)
            _logger.LogError(ex, "Unhandled exception while processing {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            _logger.LogWarning(ex, "Request failed with {StatusCode}: {Message}", statusCode, ex.Message);

        var problem = new ProblemDetails
        {
            Type = type,
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}
