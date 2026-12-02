using System.ComponentModel.DataAnnotations;

namespace ChampHeart.MVC.Models;

public class BookingCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid resource.")]
    public int ResourceId { get; set; }

    public string ResourceName { get; set; } = string.Empty;

    // Start time in UTC (ISO 8601), taken from the selected slot
    [Required(ErrorMessage = "Please select a time slot.")]
    public string Start { get; set; } = string.Empty;

    [Display(Name = "Appointment length")]
    [Range(30, 60, ErrorMessage = "Appointments are 30 or 60 minutes.")]
    public int DurationMinutes { get; set; } = 30;

    // Start time in clinic time, for display only
    public DateTime LocalStart { get; set; }
}
