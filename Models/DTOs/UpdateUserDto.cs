using System.ComponentModel.DataAnnotations;

namespace UserManagaementAPI.Models.DTOs;

/// <summary>
/// Data Transfer Object for updating an existing user.
/// All fields are optional to support partial updates (PATCH semantics).
/// </summary>
public class UpdateUserDto
{
    /// <summary>
    /// User's first name. Optional, max 50 characters.
    /// </summary>
    [StringLength(50, MinimumLength = 1, ErrorMessage = "First name must be between 1 and 50 characters")]
    public string? FirstName { get; set; }

    /// <summary>
    /// User's last name. Optional, max 50 characters.
    /// </summary>
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Last name must be between 1 and 50 characters")]
    public string? LastName { get; set; }

    /// <summary>
    /// User's email address. Optional, must be valid format if provided.
    /// </summary>
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string? Email { get; set; }
}
