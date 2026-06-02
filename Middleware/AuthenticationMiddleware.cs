using System.Security.Claims;
using System.Text;

namespace UserManagaementAPI.Middleware;

/// <summary>
/// Middleware that handles API authentication via API Key or Bearer Token.
/// </summary>
/// <remarks>
/// Best Practices Applied:
/// - Defense in depth: Multiple authentication schemes supported
/// - Principle of least privilege: Only authenticated requests proceed
/// - Secure by default: Unauthenticated requests are rejected
/// - Audit trail: All authentication attempts are logged
/// - Extensible: Easy to add new authentication schemes
/// </remarks>
public class AuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthenticationMiddleware> _logger;
    private readonly IConfiguration _configuration;

    // Paths that don't require authentication
    private static readonly HashSet<string> PublicPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/health",
        "/api/health",
        "/swagger",
        "/openapi"
    };

    public AuthenticationMiddleware(
        RequestDelegate next,
        ILogger<AuthenticationMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip authentication for public paths
        if (IsPublicPath(context.Request.Path))
        {
            await _next(context);
            return;
        }

        // Skip authentication in development mode (optional - controlled by config)
        if (ShouldBypassAuthInDevelopment(context))
        {
            _logger.LogWarning("Authentication bypassed in development mode for {Path}", context.Request.Path);
            await _next(context);
            return;
        }

        // Try to authenticate the request
        var authResult = await AuthenticateRequestAsync(context);

        if (!authResult.IsAuthenticated)
        {
            _logger.LogWarning(
                "Authentication failed for {Method} {Path} | IP: {IP} | Reason: {Reason}",
                context.Request.Method,
                context.Request.Path,
                context.Connection.RemoteIpAddress,
                authResult.FailureReason
            );

            await WriteUnauthorizedResponseAsync(context, authResult.FailureReason);
            return;
        }

        // Set the authenticated user
        context.User = authResult.Principal!;

        _logger.LogInformation(
            "Authentication successful for {Method} {Path} | User: {User} | Scheme: {Scheme}",
            context.Request.Method,
            context.Request.Path,
            authResult.Principal.Identity?.Name ?? "Unknown",
            authResult.Scheme
        );

        await _next(context);
    }

    private async Task<AuthenticationResult> AuthenticateRequestAsync(HttpContext context)
    {
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();

        if (string.IsNullOrWhiteSpace(authHeader))
        {
            return AuthenticationResult.Failed("Missing Authorization header");
        }

        // Try API Key authentication
        if (authHeader.StartsWith("ApiKey ", StringComparison.OrdinalIgnoreCase))
        {
            return await AuthenticateWithApiKeyAsync(authHeader);
        }

        // Try Bearer token authentication
        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return await AuthenticateWithBearerTokenAsync(authHeader);
        }

        return AuthenticationResult.Failed($"Unsupported authentication scheme. Use 'ApiKey' or 'Bearer'");
    }

    private async Task<AuthenticationResult> AuthenticateWithApiKeyAsync(string authHeader)
    {
        var apiKey = authHeader["ApiKey ".Length..].Trim();

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return AuthenticationResult.Failed("API Key is empty");
        }

        // Validate API key against configuration
        var validApiKeys = _configuration.GetSection("Authentication:ApiKeys").Get<ApiKeyConfig[]>() ?? [];

        var matchingKey = validApiKeys.FirstOrDefault(k => k.Key == apiKey);

        if (matchingKey is null)
        {
            // Log potential security threat
            _logger.LogWarning("Invalid API Key attempted: {ApiKey}", MaskApiKey(apiKey));
            await Task.Delay(TimeSpan.FromSeconds(1)); // Prevent brute force
            return AuthenticationResult.Failed("Invalid API Key");
        }

        // Check if API key is active
        if (!matchingKey.IsActive)
        {
            return AuthenticationResult.Failed("API Key is inactive");
        }

        // Check expiration
        if (matchingKey.ExpiresAt.HasValue && matchingKey.ExpiresAt.Value < DateTime.UtcNow)
        {
            return AuthenticationResult.Failed("API Key has expired");
        }

        // Create claims principal
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, matchingKey.Name),
            new(ClaimTypes.NameIdentifier, matchingKey.Id),
            new("ApiKeyId", matchingKey.Id),
            new("AuthScheme", "ApiKey")
        };

        // Add role claims
        foreach (var role in matchingKey.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, "ApiKey");
        var principal = new ClaimsPrincipal(identity);

        return AuthenticationResult.Success(principal, "ApiKey");
    }

    private async Task<AuthenticationResult> AuthenticateWithBearerTokenAsync(string authHeader)
    {
        var token = authHeader["Bearer ".Length..].Trim();

        if (string.IsNullOrWhiteSpace(token))
        {
            return AuthenticationResult.Failed("Bearer token is empty");
        }

        // For demonstration: Simple token validation
        // In production, use JWT validation with Microsoft.AspNetCore.Authentication.JwtBearer

        // Example: Validate against a simple token store
        var validTokens = _configuration.GetSection("Authentication:BearerTokens").Get<BearerTokenConfig[]>() ?? [];

        var matchingToken = validTokens.FirstOrDefault(t => t.Token == token);

        if (matchingToken is null)
        {
            _logger.LogWarning("Invalid Bearer token attempted");
            await Task.Delay(TimeSpan.FromSeconds(1)); // Prevent brute force
            return AuthenticationResult.Failed("Invalid Bearer token");
        }

        // Check expiration
        if (matchingToken.ExpiresAt < DateTime.UtcNow)
        {
            return AuthenticationResult.Failed("Bearer token has expired");
        }

        // Create claims principal
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, matchingToken.Username),
            new(ClaimTypes.NameIdentifier, matchingToken.UserId),
            new("AuthScheme", "Bearer")
        };

        // Add role claims
        foreach (var role in matchingToken.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, "Bearer");
        var principal = new ClaimsPrincipal(identity);

        return AuthenticationResult.Success(principal, "Bearer");
    }

    private bool IsPublicPath(PathString path)
    {
        // Check if path starts with any public path
        return PublicPaths.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));
    }

    private bool ShouldBypassAuthInDevelopment(HttpContext context)
    {
        var bypassInDev = _configuration.GetValue<bool>("Authentication:BypassInDevelopment", false);
        var isDevelopment = context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment();

        return bypassInDev && isDevelopment;
    }

    private async Task WriteUnauthorizedResponseAsync(HttpContext context, string reason)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/problem+json";

        var problemDetails = new
        {
            type = "https://datatracker.ietf.org/doc/html/rfc7235#section-3.1",
            title = "Unauthorized",
            status = StatusCodes.Status401Unauthorized,
            detail = reason,
            traceId = context.TraceIdentifier,
            timestamp = DateTime.UtcNow.ToString("o")
        };

        await context.Response.WriteAsJsonAsync(problemDetails);
    }

    private static string MaskApiKey(string apiKey)
    {
        if (apiKey.Length <= 8)
            return "****";

        return $"{apiKey[..4]}****{apiKey[^4..]}";
    }
}

/// <summary>
/// Result of an authentication attempt.
/// </summary>
public class AuthenticationResult
{
    public bool IsAuthenticated { get; init; }
    public ClaimsPrincipal? Principal { get; init; }
    public string? FailureReason { get; init; }
    public string? Scheme { get; init; }

    public static AuthenticationResult Success(ClaimsPrincipal principal, string scheme) =>
        new() { IsAuthenticated = true, Principal = principal, Scheme = scheme };

    public static AuthenticationResult Failed(string reason) =>
        new() { IsAuthenticated = false, FailureReason = reason };
}

/// <summary>
/// Configuration for an API Key.
/// </summary>
public class ApiKeyConfig
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required string Key { get; set; }
    public string[] Roles { get; set; } = [];
    public bool IsActive { get; set; } = true;
    public DateTime? ExpiresAt { get; set; }
}

/// <summary>
/// Configuration for a Bearer Token.
/// </summary>
public class BearerTokenConfig
{
    public required string UserId { get; set; }
    public required string Username { get; set; }
    public required string Token { get; set; }
    public string[] Roles { get; set; } = [];
    public DateTime ExpiresAt { get; set; }
}

/// <summary>
/// Extension methods for registering the authentication middleware.
/// </summary>
public static class AuthenticationMiddlewareExtensions
{
    /// <summary>
    /// Adds the authentication middleware to the application pipeline.
    /// Should be registered after error handling but before authorization.
    /// </summary>
    public static IApplicationBuilder UseApiAuthentication(this IApplicationBuilder app)
    {
        return app.UseMiddleware<AuthenticationMiddleware>();
    }
}
