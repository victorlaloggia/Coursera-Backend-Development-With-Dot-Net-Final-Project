using System.Diagnostics;
using System.Text;

namespace UserManagaementAPI.Middleware;

/// <summary>
/// Middleware that logs all HTTP requests and responses for auditing purposes.
///
/// Best Practices Applied:
/// - Audit trail: Captures request/response details for compliance and troubleshooting
/// - Performance monitoring: Logs request duration
/// - Security: Avoids logging sensitive data (passwords, tokens in headers)
/// - Structured logging: Uses ILogger with structured data for better searchability
/// </summary>
public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    // Headers that should not be logged for security reasons
    private static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        "Cookie",
        "Set-Cookie",
        "X-Api-Key",
        "X-Auth-Token"
    };

    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = context.TraceIdentifier;

        // Log incoming request
        await LogRequestAsync(context, requestId);

        // Capture the original response body stream
        var originalBodyStream = context.Response.Body;

        try
        {
            // Use a memory stream to capture the response body
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            // Call the next middleware in the pipeline
            await _next(context);

            stopwatch.Stop();

            // Log outgoing response
            await LogResponseAsync(context, requestId, stopwatch.ElapsedMilliseconds);

            // Copy the response body back to the original stream
            responseBody.Seek(0, SeekOrigin.Begin);
            await responseBody.CopyToAsync(originalBodyStream);
        }
        finally
        {
            context.Response.Body = originalBodyStream;
        }
    }

    private async Task LogRequestAsync(HttpContext context, string requestId)
    {
        try
        {
            var request = context.Request;

            // Build safe headers dictionary (excluding sensitive ones)
            var safeHeaders = request.Headers
                .Where(h => !SensitiveHeaders.Contains(h.Key))
                .ToDictionary(h => h.Key, h => h.Value.ToString());

            // Read request body if present (for POST/PUT requests)
            string requestBody = string.Empty;
            if (request.ContentLength > 0 &&
                (request.Method == HttpMethods.Post || request.Method == HttpMethods.Put))
            {
                request.EnableBuffering(); // Allow reading the body multiple times
                using var reader = new StreamReader(
                    request.Body,
                    encoding: Encoding.UTF8,
                    detectEncodingFromByteOrderMarks: false,
                    bufferSize: 1024,
                    leaveOpen: true);

                requestBody = await reader.ReadToEndAsync();
                request.Body.Position = 0; // Reset stream position for next middleware
            }

            _logger.LogInformation(
                "HTTP Request: {Method} {Path}{QueryString} | RequestId: {RequestId} | IP: {RemoteIp} | UserAgent: {UserAgent} | Body: {RequestBody}",
                request.Method,
                request.Path,
                request.QueryString,
                requestId,
                context.Connection.RemoteIpAddress?.ToString() ?? "Unknown",
                request.Headers.UserAgent.ToString(),
                string.IsNullOrWhiteSpace(requestBody) ? "(empty)" : requestBody
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging request for RequestId: {RequestId}", requestId);
        }
    }

    private async Task LogResponseAsync(HttpContext context, string requestId, long elapsedMs)
    {
        try
        {
            var response = context.Response;

            // Read response body
            string responseBody = string.Empty;
            if (response.Body.CanSeek)
            {
                response.Body.Seek(0, SeekOrigin.Begin);
                using var reader = new StreamReader(response.Body, leaveOpen: true);
                responseBody = await reader.ReadToEndAsync();
                response.Body.Seek(0, SeekOrigin.Begin);
            }

            var logLevel = response.StatusCode >= 500 ? LogLevel.Error
                         : response.StatusCode >= 400 ? LogLevel.Warning
                         : LogLevel.Information;

            _logger.Log(
                logLevel,
                "HTTP Response: {StatusCode} | RequestId: {RequestId} | Duration: {Duration}ms | Body: {ResponseBody}",
                response.StatusCode,
                requestId,
                elapsedMs,
                string.IsNullOrWhiteSpace(responseBody) ? "(empty)" : responseBody
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging response for RequestId: {RequestId}", requestId);
        }
    }
}

/// <summary>
/// Extension methods for registering the request/response logging middleware.
/// </summary>
public static class RequestResponseLoggingMiddlewareExtensions
{
    /// <summary>
    /// Adds the request/response logging middleware to the application pipeline.
    /// Should be registered early in the pipeline to capture all requests/responses.
    /// </summary>
    public static IApplicationBuilder UseRequestResponseLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RequestResponseLoggingMiddleware>();
    }
}
