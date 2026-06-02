# Authentication & Authorization Guide

Complete guide for implementing authentication and authorization in this API.

## Overview

The API supports two authentication schemes:
1. **API Key Authentication** - For service-to-service communication
2. **Bearer Token Authentication** - For user-based access

## Setup

### 1. Enable Authentication Middleware

Add to `Program.cs` **after error handling but before endpoints**:

```csharp
var app = builder.Build();

// Error handling first
app.UseGlobalExceptionHandler();
app.UseRequestResponseLogging();

// Authentication (NEW)
app.UseApiAuthentication();

// Then configure endpoints
app.MapGet("/api/users", ...);
```

### 2. Configure API Keys and Tokens

API keys and bearer tokens are configured in `appsettings.json`:

```json
{
  "Authentication": {
    "BypassInDevelopment": true,
    "ApiKeys": [
      {
        "Id": "admin-key-001",
        "Name": "Admin Service",
        "Key": "sk_test_admin_1234567890abcdef",
        "Roles": ["Admin", "User"],
        "IsActive": true,
        "ExpiresAt": null
      }
    ],
    "BearerTokens": [
      {
        "UserId": "1",
        "Username": "john.doe",
        "Token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.demo.token",
        "Roles": ["Admin"],
        "ExpiresAt": "2027-12-31T23:59:59Z"
      }
    ]
  }
}
```

## Authentication Methods

### API Key Authentication

**Header Format:**
```
Authorization: ApiKey sk_test_admin_1234567890abcdef
```

**Example with curl:**
```bash
curl -H "Authorization: ApiKey sk_test_admin_1234567890abcdef" \
     http://localhost:5102/api/users
```

**Example with .http file:**
```http
GET http://localhost:5102/api/users
Authorization: ApiKey sk_test_admin_1234567890abcdef
```

**Features:**
- Simple and secure for service-to-service communication
- Supports multiple keys with different permissions
- Can set expiration dates
- Can be activated/deactivated without changing the key

### Bearer Token Authentication

**Header Format:**
```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.demo.token
```

**Example with curl:**
```bash
curl -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.demo.token" \
     http://localhost:5102/api/users
```

**Example with .http file:**
```http
GET http://localhost:5102/api/users
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.demo.token
```

**Production Note:** The current implementation uses simple token validation. For production, replace with JWT validation using `Microsoft.AspNetCore.Authentication.JwtBearer`.

## Authorization (Role-Based Access Control)

### Protecting Endpoints with Roles

Use the authorization filter extensions to restrict access:

```csharp
// Require authentication (any authenticated user)
usersApi.MapGet("/", async (IUserService service) => { ... })
    .RequireAuthentication();

// Require specific role
usersApi.MapPost("/", async (CreateUserDto dto, IUserService service) => { ... })
    .RequireRoles("Admin");

// Require admin role (shorthand)
usersApi.MapDelete("/{id}", async (int id, IUserService service) => { ... })
    .RequireAdmin();

// Require any of multiple roles
usersApi.MapPut("/{id}", async (int id, UpdateUserDto dto, IUserService service) => { ... })
    .RequireRoles("Admin", "Moderator");
```

### Available Roles

Default roles (customize in appsettings.json):
- **Admin** - Full access to all operations
- **User** - Standard user access
- **Moderator** - Moderate content (custom role example)

## Example: Securing the Users API

```csharp
var usersApi = app.MapGroup("/api/users")
    .WithTags("Users")
    .WithOpenApi();

// Public endpoint - no authentication required
usersApi.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

// Authenticated users can view users
usersApi.MapGet("/", async (IUserService service) =>
{
    var users = await service.GetAllUsersAsync();
    return Results.Ok(users);
})
.RequireAuthentication()
.WithName("GetAllUsers");

// Only admins can create users
usersApi.MapPost("/", async (CreateUserDto dto, IUserService service) =>
{
    var user = await service.CreateUserAsync(dto);
    return Results.Created($"/api/users/{user.Id}", user);
})
.RequireAdmin()
.AddEndpointFilter<ValidationFilter<CreateUserDto>>()
.WithName("CreateUser");

// Only admins can delete users
usersApi.MapDelete("/{id}", async (int id, IUserService service) =>
{
    var deleted = await service.DeleteUserAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound();
})
.RequireAdmin()
.WithName("DeleteUser");

// Admins and moderators can update users
usersApi.MapPut("/{id}", async (int id, UpdateUserDto dto, IUserService service) =>
{
    var user = await service.UpdateUserAsync(id, dto);
    return Results.Ok(user);
})
.RequireRoles("Admin", "Moderator")
.AddEndpointFilter<ValidationFilter<UpdateUserDto>>()
.WithName("UpdateUser");
```

## Public Paths (No Authentication Required)

These paths bypass authentication automatically:
- `/health`
- `/api/health`
- `/swagger`
- `/openapi`

To modify, edit the `PublicPaths` set in `AuthenticationMiddleware.cs`.

## Development Mode Bypass

Set `"BypassInDevelopment": true` in appsettings.json to disable authentication in development.

**Warning:** This is convenient for development but should be `false` in production!

```json
{
  "Authentication": {
    "BypassInDevelopment": true
  }
}
```

## Error Responses

### 401 Unauthorized (Missing/Invalid Authentication)

```json
{
  "type": "https://datatracker.ietf.org/doc/html/rfc7235#section-3.1",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Missing Authorization header",
  "traceId": "0HMVK...",
  "timestamp": "2026-06-01T12:00:00.000Z"
}
```

### 403 Forbidden (Insufficient Permissions)

```json
{
  "type": "about:blank",
  "title": "Forbidden",
  "status": 403,
  "detail": "This resource requires one of the following roles: Admin"
}
```

## Accessing User Information in Endpoints

```csharp
usersApi.MapGet("/me", (HttpContext context) =>
{
    var user = context.User;
    
    var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var username = user.Identity?.Name;
    var roles = user.Claims
        .Where(c => c.Type == ClaimTypes.Role)
        .Select(c => c.Value)
        .ToArray();
    
    return Results.Ok(new
    {
        id = userId,
        username = username,
        roles = roles,
        isAuthenticated = user.Identity?.IsAuthenticated ?? false
    });
})
.RequireAuthentication();
```

## Security Best Practices

### ✅ DO:
- Use HTTPS in production to protect credentials in transit
- Rotate API keys regularly
- Use different API keys for different environments (dev/staging/prod)
- Set expiration dates on API keys and tokens
- Use strong, randomly generated API keys (32+ characters)
- Log all authentication attempts for security monitoring
- Implement rate limiting to prevent brute force attacks

### ❌ DON'T:
- Commit API keys to version control (use environment variables or secret managers)
- Share API keys between services
- Use the same API key in development and production
- Expose API keys in client-side code
- Disable authentication in production

## Production Recommendations

### 1. Use JWT Tokens

Replace the simple token validation with proper JWT:

```bash
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
```

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = configuration["Jwt:Issuer"],
            ValidAudience = configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(configuration["Jwt:Key"]))
        };
    });
```

### 2. Store API Keys Securely

Use Azure Key Vault, AWS Secrets Manager, or environment variables:

```csharp
var apiKey = builder.Configuration["ApiKeys:AdminKey"] 
    ?? Environment.GetEnvironmentVariable("ADMIN_API_KEY");
```

### 3. Add Rate Limiting

Install AspNetCoreRateLimit or use .NET 7+ rate limiting:

```csharp
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("fixed", options =>
    {
        options.Window = TimeSpan.FromMinutes(1);
        options.PermitLimit = 100;
    });
});
```

### 4. Enable HTTPS Only

In `Program.cs`:

```csharp
app.UseHttpsRedirection();
app.UseHsts(); // Add HSTS in production
```

## Testing Authentication

Update `UserManagaementAPI.http` with authentication:

```http
@UserManagaementAPI_HostAddress = http://localhost:5102
@AdminApiKey = sk_test_admin_1234567890abcdef
@UserApiKey = sk_test_user_abcdefghijklmnop

### Get all users (with authentication)
GET {{UserManagaementAPI_HostAddress}}/api/users
Authorization: ApiKey {{AdminApiKey}}

### Create user (admin only)
POST {{UserManagaementAPI_HostAddress}}/api/users
Authorization: ApiKey {{AdminApiKey}}
Content-Type: application/json

{
    "firstName": "John",
    "lastName": "Doe",
    "email": "john.doe@example.com"
}

### Try to access without authentication (should fail with 401)
GET {{UserManagaementAPI_HostAddress}}/api/users

### Try to create user with User role (should fail with 403)
POST {{UserManagaementAPI_HostAddress}}/api/users
Authorization: ApiKey {{UserApiKey}}
Content-Type: application/json

{
    "firstName": "Jane",
    "lastName": "Smith",
    "email": "jane.smith@example.com"
}
```
