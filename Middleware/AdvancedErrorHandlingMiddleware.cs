using System.Net;
using System.Text.Json;
using UserManagaementAPI.Exceptions;

namespace UserManagaementAPI.Middleware;

/// <summary>
/// Advanced error handling middleware with comprehensive exception handling,
/// detailed error responses, and correlation tracking.
/// </summary>
/// <remarks>
/// Best Practices Applied:
/// - Centralized error handling prevents code duplication across the application
/// - RFC 7807 Problem Details format for consistent, machine-readable error responses
/// - Correlation IDs enable request tracing across distributed systems
/// - Environment-aware responses prevent sensitive data exposure in production
/// - Comprehensive logging with context for debugging and monitoring
/// - Custom exception types mapped to appropriate HTTP status codes
/// </remarks>
public class AdvancedErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AdvancedErrorHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public AdvancedErrorHandlingMiddleware(
        RequestDelegate next,
        ILogger<AdvancedErrorHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.TraceIdentifier;

        // Determine the appropriate status code and error details based on exception type
        var (statusCode, title, errorType) = MapExceptionToHttpStatus(exception);

        // Log the exception with appropriate severity
        LogException(exception, statusCode, correlationId, context);

        // Build the error response
        var problemDetails = BuildProblemDetails(
            context,
            exception,
            statusCode,
            title,
            errorType,
            correlationId
        );

        // Write the response
        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";

        var json = JsonSerializer.Serialize(problemDetails, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = _environment.IsDevelopment()
        });

        await context.Response.WriteAsync(json);
    }

    private (HttpStatusCode StatusCode, string Title, string ErrorType) MapExceptionToHttpStatus(Exception exception)
    {
        return exception switch
        {
            // Custom application exceptions
            NotFoundException => (
                HttpStatusCode.NotFound,
                "Resource Not Found",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.4"
            ),
            ConflictException => (
                HttpStatusCode.Conflict,
                "Conflict",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.8"
            ),
            BusinessValidationException => (
                HttpStatusCode.UnprocessableEntity,
                "Business Validation Failed",
                "https://datatracker.ietf.org/doc/html/rfc4918#section-11.2"
            ),

            // Client errors (4xx)
            KeyNotFoundException => (
                HttpStatusCode.NotFound,
                "Resource Not Found",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.4"
            ),
            ArgumentNullException or ArgumentException => (
                HttpStatusCode.BadRequest,
                "Invalid Request",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.1"
            ),
            InvalidOperationException => (
                HttpStatusCode.BadRequest,
                "Invalid Operation",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.1"
            ),
            UnauthorizedAccessException => (
                HttpStatusCode.Unauthorized,
                "Unauthorized Access",
                "https://datatracker.ietf.org/doc/html/rfc7235#section-3.1"
            ),

            // Server errors (5xx)
            NotImplementedException => (
                HttpStatusCode.NotImplemented,
                "Feature Not Implemented",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.6.2"
            ),
            TimeoutException => (
                HttpStatusCode.GatewayTimeout,
                "Request Timeout",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.6.5"
            ),

            // Default to Internal Server Error for unknown exceptions
            _ => (
                HttpStatusCode.InternalServerError,
                "Internal Server Error",
                "https://datatracker.ietf.org/doc/html/rfc7231#section-6.6.1"
            )
        };
    }

    private void LogException(Exception exception, HttpStatusCode statusCode, string correlationId, HttpContext context)
    {
        var logLevel = statusCode switch
        {
            HttpStatusCode.InternalServerError => LogLevel.Error,
            >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError => LogLevel.Warning,
            _ => LogLevel.Error
        };

        _logger.Log(
            logLevel,
            exception,
            "Unhandled exception occurred. CorrelationId: {CorrelationId} | Path: {Path} | Method: {Method} | StatusCode: {StatusCode}",
            correlationId,
            context.Request.Path,
            context.Request.Method,
            (int)statusCode
        );
    }

    private object BuildProblemDetails(
        HttpContext context,
        Exception exception,
        HttpStatusCode statusCode,
        string title,
        string errorType,
        string correlationId)
    {
        var problemDetails = new Dictionary<string, object>
        {
            ["type"] = errorType,
            ["title"] = title,
            ["status"] = (int)statusCode,
            ["traceId"] = correlationId,
            ["instance"] = context.Request.Path.ToString(),
            ["timestamp"] = DateTime.UtcNow.ToString("o")
        };

        // Include exception details only in development environment
        if (_environment.IsDevelopment())
        {
            problemDetails["detail"] = exception.Message;
            problemDetails["exceptionType"] = exception.GetType().Name;

            // Include stack trace for debugging
            if (exception.StackTrace is not null)
            {
                problemDetails["stackTrace"] = exception.StackTrace
                    .Split('\n')
                    .Select(line => line.Trim())
                    .ToArray();
            }

            // Include inner exception details if present
            if (exception.InnerException is not null)
            {
                problemDetails["innerException"] = new
                {
                    type = exception.InnerException.GetType().Name,
                    message = exception.InnerException.Message
                };
            }
        }
        else
        {
            // In production, provide a generic message
            problemDetails["detail"] = statusCode >= HttpStatusCode.InternalServerError
                ? "An unexpected error occurred. Please contact support if the problem persists."
                : exception.Message;
        }

        // Add additional context for specific exception types
        if (exception is ArgumentException argEx && !string.IsNullOrEmpty(argEx.ParamName))
        {
            problemDetails["invalidParameter"] = argEx.ParamName;
        }

        // Add validation errors for BusinessValidationException
        if (exception is BusinessValidationException businessEx && businessEx.ValidationErrors.Count > 0)
        {
            problemDetails["errors"] = businessEx.ValidationErrors;
        }

        // Add resource details for NotFoundException
        if (exception is NotFoundException notFoundEx)
        {
            if (!string.IsNullOrEmpty(notFoundEx.ResourceType))
            {
                problemDetails["resourceType"] = notFoundEx.ResourceType;
            }
            if (notFoundEx.ResourceId is not null)
            {
                problemDetails["resourceId"] = notFoundEx.ResourceId;
            }
        }

        // Add conflict details for ConflictException
        if (exception is ConflictException conflictEx)
        {
            if (!string.IsNullOrEmpty(conflictEx.ConflictingField))
            {
                problemDetails["conflictingField"] = conflictEx.ConflictingField;
            }
            if (conflictEx.ConflictingValue is not null)
            {
                problemDetails["conflictingValue"] = conflictEx.ConflictingValue;
            }
        }

        return problemDetails;
    }
}

/// <summary>
/// Extension methods for registering the advanced error handling middleware.
/// </summary>
public static class AdvancedErrorHandlingMiddlewareExtensions
{
    /// <summary>
    /// Adds the advanced error handling middleware to the application pipeline.
    /// This should be one of the first middleware in the pipeline to catch all exceptions.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseAdvancedErrorHandling(this IApplicationBuilder app)
    {
        return app.UseMiddleware<AdvancedErrorHandlingMiddleware>();
    }
}
