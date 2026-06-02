using UserManagaementAPI.Models;

namespace UserManagaementAPI.Data;

/// <summary>
/// Repository interface for User data access operations.
/// Follows the Repository Pattern to abstract data persistence.
/// This enables easy swapping of data stores (in-memory, SQL, NoSQL, etc.).
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Retrieves all users from the data store.
    /// </summary>
    /// <returns>Collection of all users.</returns>
    Task<IEnumerable<User>> GetAllAsync();

    /// <summary>
    /// Retrieves a specific user by their unique identifier.
    /// </summary>
    /// <param name="id">The user's unique identifier.</param>
    /// <returns>The user if found; otherwise null.</returns>
    Task<User?> GetByIdAsync(int id);

    /// <summary>
    /// Retrieves a user by their email address.
    /// </summary>
    /// <param name="email">The user's email address.</param>
    /// <returns>The user if found; otherwise null.</returns>
    Task<User?> GetByEmailAsync(string email);

    /// <summary>
    /// Adds a new user to the data store.
    /// </summary>
    /// <param name="user">The user entity to add.</param>
    /// <returns>The created user with assigned ID.</returns>
    Task<User> CreateAsync(User user);

    /// <summary>
    /// Updates an existing user in the data store.
    /// </summary>
    /// <param name="user">The user entity with updated values.</param>
    /// <returns>The updated user.</returns>
    Task<User> UpdateAsync(User user);

    /// <summary>
    /// Removes a user from the data store.
    /// </summary>
    /// <param name="id">The unique identifier of the user to delete.</param>
    /// <returns>True if the user was deleted; false if not found.</returns>
    Task<bool> DeleteAsync(int id);

    /// <summary>
    /// Checks if a user with the specified ID exists.
    /// </summary>
    /// <param name="id">The user's unique identifier.</param>
    /// <returns>True if exists; otherwise false.</returns>
    Task<bool> ExistsAsync(int id);
}
