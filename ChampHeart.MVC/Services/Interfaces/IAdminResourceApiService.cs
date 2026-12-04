using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;

namespace ChampHeart.MVC.Services.Interfaces;

public interface IAdminResourceApiService
{
    Task<ApiResult<List<ResourceResponseDTO>>> GetAllResourcesAsync();

    Task<ApiResult<ResourceResponseDTO>> GetResourceByIdAsync(int id);

    Task<ApiResult<ResourceResponseDTO>> CreateResourceAsync(CreateResourceDTO request);

    Task<ApiResult<ResourceResponseDTO>> UpdateResourceAsync(int id, UpdateResourceDTO request);

    Task<ApiResult> DeleteResourceAsync(int id);
}
