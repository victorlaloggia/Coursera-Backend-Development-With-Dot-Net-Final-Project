namespace UserManagaementAPI.Exceptions;

/// <summary>
/// Exception thrown when business validation rules are violated.
/// Maps to HTTP 422 Unprocessable Entity.
/// </summary>
/// <remarks>
/// Use this exception when the request is well-formed but cannot be processed
/// due to business logic constraints (e.g., duplicate email, insufficient funds).
/// </remarks>
public class BusinessValidationException : Exception
{
    /// <summary>
    /// Gets the validation errors associated with this exception.
    /// </summary>
    public Dictionary<string, string[]> ValidationErrors { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessValidationException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    public BusinessValidationException(string message)
        : base(message)
    {
        ValidationErrors = new Dictionary<string, string[]>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessValidationException"/> class
    /// with specific field validation errors.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="validationErrors">Dictionary of field names to error messages.</param>
    public BusinessValidationException(string message, Dictionary<string, string[]> validationErrors)
        : base(message)
    {
        ValidationErrors = validationErrors;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessValidationException"/> class
    /// with a single field validation error.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="fieldName">The name of the field that failed validation.</param>
    /// <param name="fieldError">The validation error for the field.</param>
    public BusinessValidationException(string message, string fieldName, string fieldError)
        : base(message)
    {
        ValidationErrors = new Dictionary<string, string[]>
        {
            [fieldName] = [fieldError]
        };
    }
}
