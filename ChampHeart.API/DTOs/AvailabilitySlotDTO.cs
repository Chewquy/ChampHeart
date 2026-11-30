
namespace ChampHeart.API.DTOs;

public class AvailabilitySlotDTO
{
    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public bool IsAvailable { get; set; }
}
