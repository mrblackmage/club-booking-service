using club_booking_service.Models;
using Microsoft.EntityFrameworkCore;

namespace club_booking_service.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Booking> Bookings => Set<Booking>();
}