
using ChampHeart.API.DTOs;

namespace ChampHeart.API.Services.Interfaces;

public interface IAvailabilityService
{
    Task<List<AvailabilitySlotDTO>> GetAvailabilityAsync(
        int resourceId,
        DateOnly date);
}
