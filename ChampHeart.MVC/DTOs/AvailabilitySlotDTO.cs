namespace ChampHeart.MVC.DTOs;

// Returned by GET api/resources/{id}/availability
public class AvailabilitySlotDTO
{
    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public bool IsAvailable { get; set; }
}
