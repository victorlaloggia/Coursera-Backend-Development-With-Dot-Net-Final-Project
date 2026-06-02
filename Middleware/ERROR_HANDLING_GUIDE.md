# Error Handling Middleware Guide

This guide explains how to use the advanced error handling system in this API.

## Overview

The application now has two error handling middleware options:

1. **GlobalExceptionHandlerMiddleware** - Original, simpler error handler
2. **AdvancedErrorHandlingMiddleware** - Enhanced error handler with custom exceptions

## How to Enable Advanced Error Handling

### Option 1: Replace Existing Middleware

In `Program.cs`, replace:
```csharp
app.UseGlobalExceptionHandler();
```

With:
```csharp
app.UseAdvancedErrorHandling();
```

### Option 2: Use Both (Not Recommended)

You can keep both, but only the first one in the pipeline will catch exceptions.

## Custom Exceptions

### 1. NotFoundException (HTTP 404)

Use when a resource doesn't exist:

```csharp
// Before (returning null)
public async Task<UserResponseDto?> GetUserByIdAsync(int id)
{
    var user = await _repository.GetByIdAsync(id);
    return user is null ? null : UserResponseDto.FromUser(user);
}

// After (throwing exception)
public async Task<UserResponseDto> GetUserByIdAsync(int id)
{
    var user = await _repository.GetByIdAsync(id);
    if (user is null)
    {
        throw new NotFoundException("User", id);
    }
    return UserResponseDto.FromUser(user);
}
```

**Response Example:**
```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.4",
  "title": "Resource Not Found",
  "status": 404,
  "detail": "User with identifier '123' was not found.",
  "resourceType": "User",
  "resourceId": 123,
  "traceId": "0HMVK...",
  "instance": "/api/users/123",
  "timestamp": "2026-06-01T12:00:00.000Z"
}
```

### 2. ConflictException (HTTP 409)

Use when there's a conflict (e.g., duplicate email):

```csharp
// Before (returning error tuple)
public async Task<(UserResponseDto? User, string? Error)> CreateUserAsync(CreateUserDto createDto)
{
    var existingUser = await _repository.GetByEmailAsync(createDto.Email);
    if (existingUser is not null)
    {
        return (null, "A user with this email already exists");
    }
    // ... create user
}

// After (throwing exception)
public async Task<UserResponseDto> CreateUserAsync(CreateUserDto createDto)
{
    var existingUser = await _repository.GetByEmailAsync(createDto.Email);
    if (existingUser is not null)
    {
        throw new ConflictException(
            "A user with this email already exists",
            "Email",
            createDto.Email
        );
    }
    // ... create user
}
```

**Response Example:**
```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.8",
  "title": "Conflict",
  "status": 409,
  "detail": "A user with this email already exists",
  "conflictingField": "Email",
  "conflictingValue": "john@example.com",
  "traceId": "0HMVK...",
  "instance": "/api/users",
  "timestamp": "2026-06-01T12:00:00.000Z"
}
```

### 3. BusinessValidationException (HTTP 422)

Use for complex business rule violations:

```csharp
// Example: Multiple validation errors
var errors = new Dictionary<string, string[]>
{
    ["Email"] = new[] { "Email domain is not allowed" },
    ["Age"] = new[] { "User must be at least 18 years old" }
};
throw new BusinessValidationException("Business validation failed", errors);

// Example: Single field error
throw new BusinessValidationException(
    "Invalid email domain",
    "Email",
    "Only @company.com emails are allowed"
);
```

**Response Example:**
```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc4918#section-11.2",
  "title": "Business Validation Failed",
  "status": 422,
  "detail": "Business validation failed",
  "errors": {
    "Email": ["Email domain is not allowed"],
    "Age": ["User must be at least 18 years old"]
  },
  "traceId": "0HMVK...",
  "instance": "/api/users",
  "timestamp": "2026-06-01T12:00:00.000Z"
}
```

## Refactoring Services to Use Exceptions

### Current Pattern (Tuple Returns)
```csharp
public async Task<(UserResponseDto? User, string? Error)> UpdateUserAsync(int id, UpdateUserDto dto)
{
    var user = await _repository.GetByIdAsync(id);
    if (user is null)
        return (null, "User not found");
    
    // ... update logic
    return (UserResponseDto.FromUser(updatedUser), null);
}
```

### Recommended Pattern (Exceptions)
```csharp
public async Task<UserResponseDto> UpdateUserAsync(int id, UpdateUserDto dto)
{
    var user = await _repository.GetByIdAsync(id);
    if (user is null)
        throw new NotFoundException("User", id);
    
    // ... update logic
    return UserResponseDto.FromUser(updatedUser);
}
```

## Endpoint Changes

When using exceptions, endpoints become cleaner:

### Before (Handling Tuple Returns)
```csharp
usersApi.MapPost("/", async (CreateUserDto dto, IUserService service) =>
{
    var (user, error) = await service.CreateUserAsync(dto);
    if (error is not null)
        return Results.BadRequest(new { message = error });
    return Results.Created($"/api/users/{user!.Id}", user);
});
```

### After (Exceptions Handled by Middleware)
```csharp
usersApi.MapPost("/", async (CreateUserDto dto, IUserService service) =>
{
    var user = await service.CreateUserAsync(dto);
    return Results.Created($"/api/users/{user.Id}", user);
});
```

## Benefits

1. **Cleaner Code**: No tuple unpacking or null checks in endpoints
2. **Consistent Errors**: All errors follow RFC 7807 Problem Details format
3. **Better Logging**: Structured logging with correlation IDs
4. **Environment-Aware**: Detailed errors in dev, generic in production
5. **Extensible**: Easy to add new exception types with specific HTTP status codes

## Development vs Production

### Development Environment
- Full exception details including stack traces
- Inner exception information
- Detailed error messages

### Production Environment
- Generic error messages for server errors
- No stack traces
- Still includes correlation IDs for debugging
