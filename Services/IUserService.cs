using UserManagaementAPI.Models;
using UserManagaementAPI.Models.DTOs;

namespace UserManagaementAPI.Services;

/// <summary>
/// Service interface for User business operations.
/// Follows Interface Segregation Principle - exposes only what consumers need.
/// The service layer handles business logic, validation, and DTO mapping.
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Retrieves all users.
    /// </summary>
    Task<IEnumerable<UserResponseDto>> GetAllUsersAsync();

    /// <summary>
    /// Retrieves a specific user by ID.
    /// </summary>
    /// <param name="id">The user's unique identifier.</param>
    /// <returns>The user response DTO if found; otherwise null.</returns>
    Task<UserResponseDto?> GetUserByIdAsync(int id);

    /// <summary>
    /// Creates a new user.
    /// </summary>
    /// <param name="createDto">The user creation data.</param>
    /// <returns>Result containing the created user or error message.</returns>
    Task<(UserResponseDto? User, string? Error)> CreateUserAsync(CreateUserDto createDto);

    /// <summary>
    /// Updates an existing user.
    /// </summary>
    /// <param name="id">The user's unique identifier.</param>
    /// <param name="updateDto">The user update data.</param>
    /// <returns>Result containing the updated user or error message.</returns>
    Task<(UserResponseDto? User, string? Error)> UpdateUserAsync(int id, UpdateUserDto updateDto);

    /// <summary>
    /// Deletes a user.
    /// </summary>
    /// <param name="id">The user's unique identifier.</param>
    /// <returns>True if deleted; false if not found.</returns>
    Task<bool> DeleteUserAsync(int id);
}
