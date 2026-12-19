namespace club_booking_service.Models;

public class Booking
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string SeatId { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Status { get; set; } = "pending";
}