namespace UserManagaementAPI.Exceptions;

/// <summary>
/// Exception thrown when a requested resource is not found.
/// Maps to HTTP 404 Not Found.
/// </summary>
/// <remarks>
/// Use this exception instead of returning null when a resource doesn't exist.
/// This allows the error handling middleware to automatically return 404 responses.
/// </remarks>
public class NotFoundException : Exception
{
    /// <summary>
    /// Gets the type of resource that was not found.
    /// </summary>
    public string ResourceType { get; }

    /// <summary>
    /// Gets the identifier of the resource that was not found.
    /// </summary>
    public object ResourceId { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="NotFoundException"/> class.
    /// </summary>
    /// <param name="message">The error message.</param>
    public NotFoundException(string message)
        : base(message)
    {
        ResourceType = string.Empty;
        ResourceId = string.Empty;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NotFoundException"/> class
    /// with resource details.
    /// </summary>
    /// <param name="resourceType">The type of resource (e.g., "User", "Order").</param>
    /// <param name="resourceId">The identifier of the resource.</param>
    public NotFoundException(string resourceType, object resourceId)
        : base($"{resourceType} with identifier '{resourceId}' was not found.")
    {
        ResourceType = resourceType;
        ResourceId = resourceId;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NotFoundException"/> class
    /// with a custom message and resource details.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="resourceType">The type of resource.</param>
    /// <param name="resourceId">The identifier of the resource.</param>
    public NotFoundException(string message, string resourceType, object resourceId)
        : base(message)
    {
        ResourceType = resourceType;
        ResourceId = resourceId;
    }
}
