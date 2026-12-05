using System.ComponentModel.DataAnnotations;

namespace ChampHeart.MVC.Models;

public class BookingCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a service and time.")]
    public int ResourceId { get; set; }

    // Display only. The controller always reloads the actual service from the API.
    public string ResourceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose a time slot.")]
    public string Start { get; set; } = string.Empty;

    [Display(Name = "Appointment length")]
    public int DurationMinutes { get; set; } = 30;

    // Display-only fields, never trusted when the form is posted.
    public DateTime LocalStart { get; set; }
    public bool CanBook30Minutes { get; set; }
    public bool CanBook60Minutes { get; set; }
}
