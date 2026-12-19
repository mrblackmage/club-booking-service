using Microsoft.EntityFrameworkCore;
using user_service.Data;
using user_service.Models;

var builder = WebApplication.CreateBuilder(args);

// Строка подключения приходит из environment (docker-compose), не хардкод
var conn = builder.Configuration.GetConnectionString("Default")
    ?? "Host=db;Port=5432;Database=app;Username=postgres;Password=1234";
builder.Services.AddDbContext<UserDbContext>(o => o.UseNpgsql(conn));

var app = builder.Build();

using (var s = app.Services.CreateScope())
    s.ServiceProvider.GetRequiredService<UserDbContext>().Database.EnsureCreated();

app.MapGet("/health", () => Results.Ok(new { service = "user-service", status = "ok" }));

// GET /users
app.MapGet("/users", async (UserDbContext db, ILogger<Program> log) =>
{
    log.LogInformation("GET /users");
    return await db.Users.ToListAsync();
});

// GET /users/{id}  ← этот эндпоинт вызывает booking-service
app.MapGet("/users/{id:int}", async (int id, UserDbContext db, ILogger<Program> log) =>
{
    log.LogInformation("GET /users/{Id}", id);
    var u = await db.Users.FindAsync(id);
    return u is null ? Results.NotFound() : Results.Ok(u);
});

// POST /users
app.MapPost("/users", async (User user, UserDbContext db, ILogger<Program> log) =>
{
    db.Users.Add(user);
    await db.SaveChangesAsync();
    log.LogInformation("User created: Id={Id} Name={Name}", user.Id, user.Name);
    return Results.Created($"/users/{user.Id}", user);
});

app.Run();