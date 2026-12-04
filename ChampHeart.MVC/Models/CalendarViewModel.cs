using ChampHeart.MVC.DTOs;

namespace ChampHeart.MVC.Models;

public class CalendarViewModel
{
    // First day of the month being shown
    public DateOnly Month { get; set; }

    // First and last day of the grid (full weeks, Sunday to Saturday)
    public DateOnly GridStart { get; set; }

    public DateOnly GridEnd { get; set; }

    public List<AdminBookingResponseDTO> Bookings { get; set; } = new List<AdminBookingResponseDTO>();

    // Bookings that start on a given clinic date
    public List<AdminBookingResponseDTO> BookingsOn(DateOnly date)
    {
        return Bookings
            .Where(b => DateOnly.FromDateTime(ClinicTime.ToLocal(b.StartTime)) == date)
            .OrderBy(b => b.StartTime)
            .ToList();
    }
}
