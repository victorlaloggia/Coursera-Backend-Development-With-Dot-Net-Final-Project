using System.Collections.Concurrent;
using UserManagaementAPI.Models;

namespace UserManagaementAPI.Data;

/// <summary>
/// <para>
/// Thread-safe in-memory implementation of IUserRepository.
/// Uses ConcurrentDictionary for thread safety in concurrent scenarios.
/// </para>
/// <para>
/// Best Practice: This implementation is suitable for development and testing.
/// For production, replace with a database-backed implementation (e.g., EF Core).
/// Exception Handling: All methods wrapped in try/catch for graceful error handling.
/// </para>
/// </summary>
public class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<int, User> _users = new();
    private readonly ILogger<InMemoryUserRepository> _logger;
    private int _nextId = 1;
    private readonly object _idLock = new();

    public InMemoryUserRepository(ILogger<InMemoryUserRepository> logger)
    {
        _logger = logger;
    }

    public Task<IEnumerable<User>> GetAllAsync()
    {
        try
        {
            // Return a copy to prevent external modification of internal state
            var users = _users.Values.OrderBy(u => u.Id).ToList();
            return Task.FromResult<IEnumerable<User>>(users);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving all users from repository");
            throw;
        }
    }

    public Task<User?> GetByIdAsync(int id)
    {
        try
        {
            _users.TryGetValue(id, out var user);
            return Task.FromResult(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving user with ID: {UserId} from repository", id);
            throw;
        }
    }

    public Task<User?> GetByEmailAsync(string email)
    {
        try
        {
            var user = _users.Values.FirstOrDefault(u =>
                u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving user by email from repository");
            throw;
        }
    }

    public Task<User> CreateAsync(User user)
    {
        try
        {
            // Thread-safe ID generation
            lock (_idLock)
            {
                user.Id = _nextId++;
            }

            user.CreatedAt = DateTime.UtcNow;

            if (!_users.TryAdd(user.Id, user))
            {
                _logger.LogError("Failed to add user with ID: {UserId} to repository - key already exists", user.Id);
                throw new InvalidOperationException($"User with ID {user.Id} already exists");
            }

            return Task.FromResult(user);
        }
        catch (InvalidOperationException)
        {
            throw; // Re-throw business logic exceptions
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating user in repository");
            throw;
        }
    }

    public Task<User> UpdateAsync(User user)
    {
        try
        {
            if (!_users.ContainsKey(user.Id))
            {
                _logger.LogWarning("Attempted to update non-existent user with ID: {UserId}", user.Id);
                throw new KeyNotFoundException($"User with ID {user.Id} not found");
            }

            user.UpdatedAt = DateTime.UtcNow;
            _users[user.Id] = user;
            return Task.FromResult(user);
        }
        catch (KeyNotFoundException)
        {
            throw; // Re-throw business logic exceptions
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating user with ID: {UserId} in repository", user.Id);
            throw;
        }
    }

    public Task<bool> DeleteAsync(int id)
    {
        try
        {
            return Task.FromResult(_users.TryRemove(id, out _));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting user with ID: {UserId} from repository", id);
            throw;
        }
    }

    public Task<bool> ExistsAsync(int id)
    {
        try
        {
            return Task.FromResult(_users.ContainsKey(id));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while checking existence of user with ID: {UserId}", id);
            throw;
        }
    }
}
