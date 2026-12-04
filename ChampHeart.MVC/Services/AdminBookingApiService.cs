using System.Net.Http.Json;
using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;
using ChampHeart.MVC.Services.Interfaces;

namespace ChampHeart.MVC.Services;

public class AdminBookingApiService : ApiServiceBase, IAdminBookingApiService
{
    public AdminBookingApiService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
        : base(httpClient, httpContextAccessor)
    {
    }

    // GET: api/admin/bookings
    public async Task<ApiResult<List<AdminBookingResponseDTO>>> GetAllBookingsAsync()
    {
        var response = await SendAsync(() => _httpClient.GetAsync("api/admin/bookings"));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult<List<AdminBookingResponseDTO>>.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        var bookings = await response.Content
            .ReadFromJsonAsync<List<AdminBookingResponseDTO>>();

        return ApiResult<List<AdminBookingResponseDTO>>.Ok(
            bookings ?? new List<AdminBookingResponseDTO>());
    }

    // POST: api/admin/bookings/5/approve
    public async Task<ApiResult> ApproveBookingAsync(int id)
    {
        var response = await SendAsync(() => _httpClient.PostAsync($"api/admin/bookings/{id}/approve", null));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        return ApiResult.Ok();
    }

    // POST: api/admin/bookings/5/reject
    public async Task<ApiResult> RejectBookingAsync(int id)
    {
        var response = await SendAsync(() => _httpClient.PostAsync($"api/admin/bookings/{id}/reject", null));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        return ApiResult.Ok();
    }

    // GET: api/admin/calendar?from=2026-12-01&to=2026-12-31
    public async Task<ApiResult<List<AdminBookingResponseDTO>>> GetCalendarAsync(DateOnly from, DateOnly to)
    {
        var response = await SendAsync(() => _httpClient.GetAsync(
            $"api/admin/calendar?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult<List<AdminBookingResponseDTO>>.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        var bookings = await response.Content
            .ReadFromJsonAsync<List<AdminBookingResponseDTO>>();

        return ApiResult<List<AdminBookingResponseDTO>>.Ok(
            bookings ?? new List<AdminBookingResponseDTO>());
    }
}
