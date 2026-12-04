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
        var response = await SendAsync(() => _httpClient.GetAsync("api/admin/resources"));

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

    // Find one resource in the admin list (works for inactive resources too)
    public async Task<ApiResult<ResourceResponseDTO>> GetResourceByIdAsync(int id)
    {
        var result = await GetAllResourcesAsync();

        if (!result.Success)
        {
            return ApiResult<ResourceResponseDTO>.Fail(result.ErrorMessage, result.StatusCode);
        }

        var resource = result.Data?.FirstOrDefault(r => r.Id == id);

        if (resource == null)
        {
            return ApiResult<ResourceResponseDTO>.Fail("Resource not found.", 404);
        }

        return ApiResult<ResourceResponseDTO>.Ok(resource);
    }

    // POST: api/admin/resources
    public async Task<ApiResult<ResourceResponseDTO>> CreateResourceAsync(CreateResourceDTO request)
    {
        var response = await SendAsync(() => _httpClient.PostAsJsonAsync("api/admin/resources", request));

        return await ReadResourceAsync(response);
    }

    // PUT: api/admin/resources/5
    public async Task<ApiResult<ResourceResponseDTO>> UpdateResourceAsync(int id, UpdateResourceDTO request)
    {
        var response = await SendAsync(() => _httpClient.PutAsJsonAsync($"api/admin/resources/{id}", request));

        return await ReadResourceAsync(response);
    }

    // DELETE: api/admin/resources/5 (soft delete, the resource becomes inactive)
    public async Task<ApiResult> DeleteResourceAsync(int id)
    {
        var response = await SendAsync(() => _httpClient.DeleteAsync($"api/admin/resources/{id}"));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        return ApiResult.Ok();
    }

    // Read a resource from a create or update response
    private static async Task<ApiResult<ResourceResponseDTO>> ReadResourceAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            return ApiResult<ResourceResponseDTO>.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        var resource = await response.Content.ReadFromJsonAsync<ResourceResponseDTO>();

        if (resource == null)
        {
            return ApiResult<ResourceResponseDTO>.Fail("Invalid response from the server.", 500);
        }

        return ApiResult<ResourceResponseDTO>.Ok(resource);
    }
}
