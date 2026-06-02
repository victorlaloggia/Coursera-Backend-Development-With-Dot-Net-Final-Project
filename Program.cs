using UserManagaementAPI.Data;
using UserManagaementAPI.Filters;
using UserManagaementAPI.Middleware;
using UserManagaementAPI.Models.DTOs;
using UserManagaementAPI.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Best Practice: Register services with appropriate lifetimes
// - Singleton for the repository (in-memory state should persist across requests)
// - Scoped for the service (new instance per request for isolation)
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();
builder.Services.AddScoped<IUserService, UserService>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Global exception handler - should be first in pipeline to catch all exceptions
app.UseGlobalExceptionHandler();

// Request/Response logging for auditing - logs all incoming requests and outgoing responses
app.UseRequestResponseLogging();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// ============================================================================
// User Management API Endpoints
// RESTful design following HTTP method conventions:
// - GET: Retrieve resources (safe, idempotent)
// - POST: Create new resources
// - PUT/PATCH: Update existing resources (idempotent)
// - DELETE: Remove resources (idempotent)
// ============================================================================

var usersApi = app.MapGroup("/api/users")
    .WithTags("Users")
    .WithOpenApi();

// GET /api/users - Retrieve all users
usersApi.MapGet("/", async (IUserService userService) =>
{
    var users = await userService.GetAllUsersAsync();
    return Results.Ok(users);
})
.WithName("GetAllUsers")
.WithDescription("Retrieves all users in the system")
.Produces<IEnumerable<UserResponseDto>>(StatusCodes.Status200OK);

// GET /api/users/{id} - Retrieve a specific user
usersApi.MapGet("/{id:int}", async (int id, IUserService userService) =>
{
    var user = await userService.GetUserByIdAsync(id);
    return user is null
        ? Results.NotFound(new { message = "User not found", id })
        : Results.Ok(user);
})
.WithName("GetUserById")
.WithDescription("Retrieves a specific user by their unique identifier")
.Produces<UserResponseDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

// POST /api/users - Create a new user
usersApi.MapPost("/", async (CreateUserDto createDto, IUserService userService) =>
{
    var (user, error) = await userService.CreateUserAsync(createDto);

    if (error is not null)
    {
        return Results.BadRequest(new { message = error });
    }

    return Results.Created($"/api/users/{user!.Id}", user);
})
.AddEndpointFilter<ValidationFilter<CreateUserDto>>()
.WithName("CreateUser")
.WithDescription("Creates a new user in the system")
.Produces<UserResponseDto>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest);

// PUT /api/users/{id} - Update an existing user
usersApi.MapPut("/{id:int}", async (int id, UpdateUserDto updateDto, IUserService userService) =>
{
    var (user, error) = await userService.UpdateUserAsync(id, updateDto);

    if (error == "User not found")
    {
        return Results.NotFound(new { message = error, id });
    }

    if (error is not null)
    {
        return Results.BadRequest(new { message = error });
    }

    return Results.Ok(user);
})
.AddEndpointFilter<ValidationFilter<UpdateUserDto>>()
.WithName("UpdateUser")
.WithDescription("Updates an existing user's information")
.Produces<UserResponseDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound);

// DELETE /api/users/{id} - Delete a user
usersApi.MapDelete("/{id:int}", async (int id, IUserService userService) =>
{
    var deleted = await userService.DeleteUserAsync(id);
    return deleted
        ? Results.NoContent()
        : Results.NotFound(new { message = "User not found", id });
})
.WithName("DeleteUser")
.WithDescription("Deletes a user from the system")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound);

app.Run();
