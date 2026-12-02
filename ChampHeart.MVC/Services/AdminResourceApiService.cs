using System.Net.Http.Json;
using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;
using ChampHeart.MVC.Services.Interfaces;

namespace ChampHeart.MVC.Services;

public class AdminResourceApiService : ApiServiceBase, IAdminResourceApiService
{
    public AdminResourceApiService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
        : base(httpClient, httpContextAccessor)
    {
    }

    // GET: api/admin/resources (includes inactive resources)
    public async Task<ApiResult<List<ResourceResponseDTO>>> GetAllResourcesAsync()
    {
        var response = await _httpClient.GetAsync("api/admin/resources");

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult<List<ResourceResponseDTO>>.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        var resources = await response.Content
            .ReadFromJsonAsync<List<ResourceResponseDTO>>();

        return ApiResult<List<ResourceResponseDTO>>.Ok(
            resources ?? new List<ResourceResponseDTO>());
    }
}
