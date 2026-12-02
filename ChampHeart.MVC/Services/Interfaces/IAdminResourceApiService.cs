using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;

namespace ChampHeart.MVC.Services.Interfaces;

public interface IAdminResourceApiService
{
    Task<ApiResult<List<ResourceResponseDTO>>> GetAllResourcesAsync();
}
