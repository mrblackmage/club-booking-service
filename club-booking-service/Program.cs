using club_booking_service.Data;
using club_booking_service.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Подключаем PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

// Создаём БД при запуске (для простоты)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// Health-check
app.MapGet("/health", () => new
{
    status = "ok",
    service = "club-booking-service",
    timestamp = DateTime.UtcNow
});

// GET /bookings — список всех бронирований
app.MapGet("/bookings", async (AppDbContext db) =>
{
    return await db.Bookings.ToListAsync();
});

// GET /bookings/{id} — одно бронирование
app.MapGet("/bookings/{id:int}", async (int id, AppDbContext db) =>
{
    var booking = await db.Bookings.FindAsync(id);
    return booking is not null ? Results.Ok(booking) : Results.NotFound();
});

// POST /bookings — создать бронирование
app.MapPost("/bookings", async (Booking booking, AppDbContext db) =>
{
    db.Bookings.Add(booking);
    await db.SaveChangesAsync();
    return Results.Created($"/bookings/{booking.Id}", booking);
});

// PUT /bookings/{id} — обновить бронирование
app.MapPut("/bookings/{id:int}", async (int id, Booking updatedBooking, AppDbContext db) =>
{
    var booking = await db.Bookings.FindAsync(id);
    if (booking is null) return Results.NotFound();

    booking.SeatId = updatedBooking.SeatId;
    booking.UserName = updatedBooking.UserName;
    booking.StartTime = updatedBooking.StartTime;
    booking.EndTime = updatedBooking.EndTime;
    booking.Status = updatedBooking.Status;

    await db.SaveChangesAsync();
    return Results.Ok(booking);
});

// DELETE /bookings/{id} — удалить бронирование
app.MapDelete("/bookings/{id:int}", async (int id, AppDbContext db) =>
{
    var booking = await db.Bookings.FindAsync(id);
    if (booking is null) return Results.NotFound();

    db.Bookings.Remove(booking);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();