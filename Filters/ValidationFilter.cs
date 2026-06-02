using System.ComponentModel.DataAnnotations;

namespace UserManagaementAPI.Filters;

/// <summary>
/// <para>Endpoint filter that validates request models using Data Annotations.</para>
/// <para>
/// Best Practices Applied:
/// - Separation of Concerns: Validation logic is centralized in a reusable filter
/// - Fail-Fast: Invalid requests are rejected before reaching business logic
/// - Consistent Error Responses: All validation errors follow a standard format
/// - DRY Principle: One filter handles validation for all endpoints
/// </para>
/// </summary>
/// <typeparam name="T">The type of the model to validate.</typeparam>
public class ValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            // Find the argument of type T in the endpoint parameters
            var argument = context.Arguments
                .OfType<T>()
                .FirstOrDefault();

            if (argument is null)
            {
                return Results.BadRequest(new ValidationErrorResponse
                {
                    Title = "Validation Failed",
                    Status = StatusCodes.Status400BadRequest,
                    Errors = new Dictionary<string, string[]>
                    {
                        { "Request Body", new[] { "Request body is required and cannot be empty" } }
                    }
                });
            }

            // Perform validation using Data Annotations
            var validationContext = new ValidationContext(argument);
            var validationResults = new List<ValidationResult>();

            try
            {
                if (!Validator.TryValidateObject(argument, validationContext, validationResults, validateAllProperties: true))
                {
                    var errors = validationResults
                        .Where(r => r.MemberNames.Any())
                        .GroupBy(r => r.MemberNames.First())
                        .ToDictionary(
                            g => g.Key,
                            g => g.Select(r => r.ErrorMessage ?? "Invalid value").ToArray()
                        );

                    return Results.BadRequest(new ValidationErrorResponse
                    {
                        Title = "Validation Failed",
                        Status = StatusCodes.Status400BadRequest,
                        Errors = errors
                    });
                }
            }
            catch (ValidationException ex)
            {
                // Handle validation-specific exceptions (e.g., custom validators throwing)
                return Results.BadRequest(new ValidationErrorResponse
                {
                    Title = "Validation Error",
                    Status = StatusCodes.Status400BadRequest,
                    Errors = new Dictionary<string, string[]>
                    {
                        { "Validation", new[] { ex.Message } }
                    }
                });
            }

            return await next(context);
        }
        catch (Exception ex)
        {
            // Log would go here in production (ILogger injection)
            // Catch unexpected errors to prevent exposing internal details
            return Results.Problem(
                title: "An unexpected error occurred during request processing",
                statusCode: StatusCodes.Status500InternalServerError,
                detail: ex.Message // In production, consider hiding this detail
            );
        }
    }
}

/// <summary>
/// Standardized validation error response following RFC 7807 Problem Details pattern.
/// Provides consistent error structure for API consumers.
/// </summary>
public class ValidationErrorResponse
{
    /// <summary>
    /// A short, human-readable summary of the problem.
    /// </summary>
    public required string Title { get; set; }

    /// <summary>
    /// The HTTP status code for this error.
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// A dictionary of field names to their validation error messages.
    /// </summary>
    public Dictionary<string, string[]> Errors { get; set; } = new();
}
