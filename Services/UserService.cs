using UserManagaementAPI.Data;
using UserManagaementAPI.Models;
using UserManagaementAPI.Models.DTOs;

namespace UserManagaementAPI.Services;

/// <summary>
/// <para>Service implementation handling User business logic.</para>
/// <para>
/// Best Practices Applied:
/// - Single Responsibility: Handles only user-related business logic
/// - Dependency Injection: Repository is injected, enabling testability
/// - DTO Pattern: Separates internal entities from API contracts
/// - Validation: Business rules enforced before data operations
/// - Exception Handling: All methods wrapped in try/catch for graceful error handling
/// </para>
/// </summary>
public class UserService : IUserService
{
    private readonly IUserRepository _repository;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository repository, ILogger<UserService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IEnumerable<UserResponseDto>> GetAllUsersAsync()
    {
        try
        {
            var users = await _repository.GetAllAsync();
            return users.Select(UserResponseDto.FromUser);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving all users");
            throw; // Re-throw to let the caller handle it appropriately
        }
    }

    public async Task<UserResponseDto?> GetUserByIdAsync(int id)
    {
        try
        {
            var user = await _repository.GetByIdAsync(id);
            return user is null ? null : UserResponseDto.FromUser(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving user with ID: {UserId}", id);
            throw;
        }
    }

    public async Task<(UserResponseDto? User, string? Error)> CreateUserAsync(CreateUserDto createDto)
    {
        try
        {
            // Business rule: Email must be unique
            var existingUser = await _repository.GetByEmailAsync(createDto.Email);
            if (existingUser is not null)
            {
                _logger.LogWarning("Attempted to create user with duplicate email: {Email}", createDto.Email);
                return (null, "A user with this email already exists");
            }

            var user = new User
            {
                FirstName = createDto.FirstName.Trim(),
                LastName = createDto.LastName.Trim(),
                Email = createDto.Email.ToLowerInvariant().Trim()
            };

            var createdUser = await _repository.CreateAsync(user);
            _logger.LogInformation("Created user with ID: {UserId}", createdUser.Id);
            
            return (UserResponseDto.FromUser(createdUser), null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while creating user with email: {Email}", createDto.Email);
            return (null, "An unexpected error occurred while creating the user");
        }
    }

    public async Task<(UserResponseDto? User, string? Error)> UpdateUserAsync(int id, UpdateUserDto updateDto)
    {
        try
        {
            var user = await _repository.GetByIdAsync(id);
            if (user is null)
            {
                return (null, "User not found");
            }

            // Business rule: If email is being changed, ensure it's unique
            if (!string.IsNullOrEmpty(updateDto.Email) && 
                !updateDto.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase))
            {
                var existingUser = await _repository.GetByEmailAsync(updateDto.Email);
                if (existingUser is not null)
                {
                    _logger.LogWarning("Attempted to update user {UserId} with duplicate email: {Email}", id, updateDto.Email);
                    return (null, "A user with this email already exists");
                }
                user.Email = updateDto.Email.ToLowerInvariant().Trim();
            }

            // Apply partial updates - only update fields that are provided
            if (!string.IsNullOrEmpty(updateDto.FirstName))
            {
                user.FirstName = updateDto.FirstName.Trim();
            }

            if (!string.IsNullOrEmpty(updateDto.LastName))
            {
                user.LastName = updateDto.LastName.Trim();
            }

            var updatedUser = await _repository.UpdateAsync(user);
            _logger.LogInformation("Updated user with ID: {UserId}", id);
            
            return (UserResponseDto.FromUser(updatedUser), null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while updating user with ID: {UserId}", id);
            return (null, "An unexpected error occurred while updating the user");
        }
    }

    public async Task<bool> DeleteUserAsync(int id)
    {
        try
        {
            var deleted = await _repository.DeleteAsync(id);
            if (deleted)
            {
                _logger.LogInformation("Deleted user with ID: {UserId}", id);
            }
            return deleted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting user with ID: {UserId}", id);
            throw;
        }
    }
}
