using System.ComponentModel.DataAnnotations;

namespace UserManagaementAPI.Models.DTOs;

/// <summary>
/// Data Transfer Object for creating a new user.
/// Separates the API contract from the internal entity representation.
/// </summary>
public class CreateUserDto
{
    /// <summary>
    /// User's first name. Required, max 50 characters.
    /// </summary>
    [Required(ErrorMessage = "First name is required")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "First name must be between 1 and 50 characters")]
    public required string FirstName { get; set; }

    /// <summary>
    /// User's last name. Required, max 50 characters.
    /// </summary>
    [Required(ErrorMessage = "Last name is required")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Last name must be between 1 and 50 characters")]
    public required string LastName { get; set; }

    /// <summary>
    /// User's email address. Required and must be valid email format.
    /// </summary>
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public required string Email { get; set; }
}
