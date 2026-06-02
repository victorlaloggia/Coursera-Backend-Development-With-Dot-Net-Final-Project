using System.Security.Claims;

namespace UserManagaementAPI.Filters;

/// <summary>
/// Endpoint filter that requires specific roles.
/// </summary>
public class RequireRolesFilter : IEndpointFilter
{
    private readonly string[] _requiredRoles;

    public RequireRolesFilter(params string[] requiredRoles)
    {
        _requiredRoles = requiredRoles ?? [];
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var user = httpContext.User;
        var logger = httpContext.RequestServices.GetRequiredService<ILogger<RequireRolesFilter>>();

        // Check if user is authenticated
        if (user?.Identity?.IsAuthenticated != true)
        {
            logger.LogWarning("Unauthenticated access attempt to {Path}", httpContext.Request.Path);
            return Results.Problem(
                title: "Unauthorized",
                statusCode: StatusCodes.Status401Unauthorized,
                detail: "Authentication is required to access this resource"
            );
        }

        // If no specific roles required, just authentication is enough
        if (_requiredRoles.Length == 0)
        {
            return await next(context);
        }

        // Check if user has any of the required roles
        var userRoles = user.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var hasRequiredRole = _requiredRoles.Any(role => userRoles.Contains(role));

        if (!hasRequiredRole)
        {
            var userName = user.Identity.Name ?? "Unknown";
            logger.LogWarning(
                "Authorization failed for user {User} on {Path}. Required roles: [{RequiredRoles}], User roles: [{UserRoles}]",
                userName,
                httpContext.Request.Path,
                string.Join(", ", _requiredRoles),
                string.Join(", ", userRoles)
            );

            return Results.Problem(
                title: "Forbidden",
                statusCode: StatusCodes.Status403Forbidden,
                detail: $"This resource requires one of the following roles: {string.Join(", ", _requiredRoles)}"
            );
        }

        return await next(context);
    }
}

/// <summary>
/// Extension methods for adding authorization filters to endpoints.
/// </summary>
public static class AuthorizationFilterExtensions
{
    /// <summary>
    /// Requires the user to be authenticated (any authenticated user can access).
    /// </summary>
    public static TBuilder RequireAuthentication<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.AddEndpointFilter(new RequireRolesFilter());
    }

    /// <summary>
    /// Requires the user to have one of the specified roles.
    /// </summary>
    public static TBuilder RequireRoles<TBuilder>(this TBuilder builder, params string[] roles)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.AddEndpointFilter(new RequireRolesFilter(roles));
    }

    /// <summary>
    /// Requires the user to have the Admin role.
    /// </summary>
    public static TBuilder RequireAdmin<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.RequireRoles("Admin");
    }
}
