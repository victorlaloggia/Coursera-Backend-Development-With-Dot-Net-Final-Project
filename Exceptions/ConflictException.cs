namespace UserManagaementAPI.Exceptions;

/// <summary>
/// Exception thrown when a request conflicts with the current state of the server.
/// Maps to HTTP 409 Conflict.
/// </summary>
/// <remarks>
/// Use this exception for conflicts like:
/// - Duplicate resource creation (e.g., email already exists)
/// - Concurrent modification conflicts
/// - State transition violations
/// </remarks>
public class ConflictException : Exception
{
    /// <summary>
    /// Gets the name of the conflicting field or property.
    /// </summary>
    public string? ConflictingField { get; }

    /// <summary>
    /// Gets the conflicting value.
    /// </summary>
    public object? ConflictingValue { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ConflictException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    public ConflictException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ConflictException"/> class
    /// with conflict details.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="conflictingField">The name of the field causing the conflict.</param>
    /// <param name="conflictingValue">The value that caused the conflict.</param>
    public ConflictException(string message, string conflictingField, object? conflictingValue = null)
        : base(message)
    {
        ConflictingField = conflictingField;
        ConflictingValue = conflictingValue;
    }
}
