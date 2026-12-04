using System.Net.Http.Json;
using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;
using ChampHeart.MVC.Services.Interfaces;

namespace ChampHeart.MVC.Services;

public class ResourceApiService : ApiServiceBase, IResourceApiService
{
    public ResourceApiService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
        : base(httpClient, httpContextAccessor)
    {
    }

    // GET: api/resources?search=&category=&date=
    public async Task<ApiResult<List<ResourceResponseDTO>>> GetResourcesAsync(
        string? search, string? category, DateOnly? date)
    {
        var query = new List<string>();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query.Add($"search={Uri.EscapeDataString(search)}");
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query.Add($"category={Uri.EscapeDataString(category)}");
        }

        if (date.HasValue)
        {
            query.Add($"date={date.Value:yyyy-MM-dd}");
        }

        var url = "api/resources";

        if (query.Count > 0)
        {
            url += "?" + string.Join("&", query);
        }

        var response = await SendAsync(() => _httpClient.GetAsync(url));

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

    // GET: api/resources/5
    public async Task<ApiResult<ResourceResponseDTO>> GetResourceByIdAsync(int id)
    {
        var response = await SendAsync(() => _httpClient.GetAsync($"api/resources/{id}"));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult<ResourceResponseDTO>.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        var resource = await response.Content.ReadFromJsonAsync<ResourceResponseDTO>();

        if (resource == null)
        {
            return ApiResult<ResourceResponseDTO>.Fail("Resource not found.", 404);
        }

        return ApiResult<ResourceResponseDTO>.Ok(resource);
    }

    // GET: api/resources/5/availability?date=2026-12-03
    public async Task<ApiResult<List<AvailabilitySlotDTO>>> GetAvailabilityAsync(
        int id, DateOnly date)
    {
        var response = await SendAsync(() => _httpClient.GetAsync(
            $"api/resources/{id}/availability?date={date:yyyy-MM-dd}"));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult<List<AvailabilitySlotDTO>>.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        var slots = await response.Content
            .ReadFromJsonAsync<List<AvailabilitySlotDTO>>();

        return ApiResult<List<AvailabilitySlotDTO>>.Ok(
            slots ?? new List<AvailabilitySlotDTO>());
    }
}
