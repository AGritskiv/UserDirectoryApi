using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// In-memory data store with sample corporate users
var users = new List<UserProfile>
{
    new UserProfile { Id = 1, FullName = "Oksana Grit", Email = "oksana.grit@moscov.com", Department = "HR", CreatedAt = DateTime.UtcNow.AddDays(-10) },
    new UserProfile { Id = 2, FullName = "Andrey Grit", Email = "m.vance@techcorp.io", Department = "Design", CreatedAt = DateTime.UtcNow.AddDays(-5) }
};

// ==========================================
// 1. CUSTOM MIDDLEWARE PIPELINE
// ==========================================

// Global Exception Handling Middleware (Added during Copilot debugging session)
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[CRITICAL ERROR] {DateTime.UtcNow:O} - {ex.Message}");
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { message = "An unexpected error occurred on the server." });
    }
});

// Request Timing & Audit Logging Middleware
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    Console.WriteLine($"[AUDIT] --> {context.Request.Method} {context.Request.Path}");
    
    await next();
    
    stopwatch.Stop();
    Console.WriteLine($"[AUDIT] <-- {context.Response.StatusCode} completed in {stopwatch.ElapsedMilliseconds}ms");
});

// Simple API Key Authentication Middleware for write operations
app.Use(async (context, next) =>
{
    if (HttpMethods.IsPost(context.Request.Method) || 
        HttpMethods.IsPut(context.Request.Method) || 
        HttpMethods.IsDelete(context.Request.Method))
    {
        if (!context.Request.Headers.TryGetValue("X-Api-Key", out var apiKey) || apiKey != "11-47-2026")
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized. Missing or invalid 'X-Api-Key' header." });
            return;
        }
    }
    await next();
});

// ==========================================
// 2. CRUD ENDPOINTS & VALIDATION
// ==========================================

// GET: Retrieve all users (supports optional ?department= filter)
app.MapGet("/api/users", (string? department) =>
{
    if (!string.IsNullOrWhiteSpace(department))
    {
        var filtered = users.Where(u => u.Department.Equals(department, StringComparison.OrdinalIgnoreCase)).ToList();
        return Results.Ok(filtered);
    }
    return Results.Ok(users);
});

// GET: Retrieve a specific user by ID
app.MapGet("/api/users/{id:int}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    return user is not null 
        ? Results.Ok(user) 
        : Results.NotFound(new { error = $"User with ID {id} does not exist." });
});

// POST: Register a new user with validation and duplicate email check
app.MapPost("/api/users", (UserInputDto input) =>
{
    var validationErrors = ValidateUserInput(input);
    if (validationErrors.Count > 0)
        return Results.BadRequest(new { errors = validationErrors });

    if (users.Any(u => u.Email.Equals(input.Email, StringComparison.OrdinalIgnoreCase)))
        return Results.Conflict(new { error = "A user with this email address already exists." });

    var createdUser = new UserProfile
    {
        Id = users.Count > 0 ? users.Max(u => u.Id) + 1 : 1,
        FullName = input.FullName.Trim(),
        Email = input.Email.Trim().ToLowerInvariant(),
        Department = string.IsNullOrWhiteSpace(input.Department) ? "General" : input.Department.Trim(),
        CreatedAt = DateTime.UtcNow
    };

    users.Add(createdUser);
    return Results.Created($"/api/users/{createdUser.Id}", createdUser);
});

// PUT: Update an existing user
app.MapPut("/api/users/{id:int}", (int id, UserInputDto input) =>
{
    var existingUser = users.FirstOrDefault(u => u.Id == id);
    if (existingUser is null)
        return Results.NotFound(new { error = $"User with ID {id} does not exist." });

    var validationErrors = ValidateUserInput(input);
    if (validationErrors.Count > 0)
        return Results.BadRequest(new { errors = validationErrors });

    if (users.Any(u => u.Id != id && u.Email.Equals(input.Email, StringComparison.OrdinalIgnoreCase)))
        return Results.Conflict(new { error = "Another user is already registered with this email." });

    existingUser.FullName = input.FullName.Trim();
    existingUser.Email = input.Email.Trim().ToLowerInvariant();
    existingUser.Department = string.IsNullOrWhiteSpace(input.Department) ? existingUser.Department : input.Department.Trim();

    return Results.Ok(existingUser);
});

// DELETE: Remove a user by ID
app.MapDelete("/api/users/{id:int}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    if (user is null)
        return Results.NotFound(new { error = $"User with ID {id} does not exist." });

    users.Remove(user);
    return Results.NoContent();
});

app.Run();

// ==========================================
// 3. HELPER METHODS & DATA MODELS
// ==========================================

static List<string> ValidateUserInput(UserInputDto input)
{
    var errors = new List<string>();

    if (string.IsNullOrWhiteSpace(input.FullName) || input.FullName.Trim().Length < 3)
        errors.Add("FullName is required and must contain at least 3 characters.");

    if (string.IsNullOrWhiteSpace(input.Email) || !new EmailAddressAttribute().IsValid(input.Email))
        errors.Add("A valid Email format is required.");

    return errors;
}

public class UserProfile
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = "General";
    public DateTime CreatedAt { get; set; }
}

public record UserInputDto(string FullName, string Email, string? Department);
