namespace UserManagaementAPI.Models.DTOs;

/// <summary>
/// Data Transfer Object for user responses.
/// Controls what data is exposed to API consumers.
/// </summary>
public class UserResponseDto
{
    public int Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Computed full name for convenience.
    /// </summary>
    public string FullName => $"{FirstName} {LastName}";

    /// <summary>
    /// Maps a User entity to a UserResponseDto.
    /// </summary>
    public static UserResponseDto FromUser(User user) => new()
    {
        Id = user.Id,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Email = user.Email,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };
}
