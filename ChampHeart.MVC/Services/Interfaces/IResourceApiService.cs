using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;

namespace ChampHeart.MVC.Services.Interfaces;

public interface IResourceApiService
{
    Task<ApiResult<List<ResourceResponseDTO>>> GetResourcesAsync(
        string? search, string? category, DateOnly? date);

    Task<ApiResult<ResourceResponseDTO>> GetResourceByIdAsync(int id);

    Task<ApiResult<List<AvailabilitySlotDTO>>> GetAvailabilityAsync(int id, DateOnly date);
}
