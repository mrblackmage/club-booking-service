var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { service = "notification-service", status = "ok" }));

app.MapPost("/notifications", (NotificationPayload payload, ILogger<Program> log) =>
{
    // Имитация отправки push: пишем в консоль → видно в docker compose logs
    log.LogInformation("PUSH sent to user {UserId}: {Message}", payload.UserId, payload.Message);
    return Results.Ok(new { delivered = true });
});

app.Run();

record NotificationPayload(int UserId, string Message);