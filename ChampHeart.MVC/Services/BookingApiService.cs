using System.Net.Http.Json;
using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;
using ChampHeart.MVC.Services.Interfaces;

namespace ChampHeart.MVC.Services;

public class BookingApiService : ApiServiceBase, IBookingApiService
{
    public BookingApiService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
        : base(httpClient, httpContextAccessor)
    {
    }

    // POST: api/bookings
    public async Task<ApiResult<BookingResponseDTO>> CreateBookingAsync(CreateBookingDTO request)
    {
        var response = await SendAsync(() => _httpClient.PostAsJsonAsync("api/bookings", request));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult<BookingResponseDTO>.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        var booking = await response.Content.ReadFromJsonAsync<BookingResponseDTO>();

        if (booking == null)
        {
            return ApiResult<BookingResponseDTO>.Fail("Invalid response from the server.", 500);
        }

        return ApiResult<BookingResponseDTO>.Ok(booking);
    }

    // GET: api/bookings/mine
    public async Task<ApiResult<List<BookingResponseDTO>>> GetMyBookingsAsync()
    {
        var response = await SendAsync(() => _httpClient.GetAsync("api/bookings/mine"));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult<List<BookingResponseDTO>>.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        var bookings = await response.Content
            .ReadFromJsonAsync<List<BookingResponseDTO>>();

        return ApiResult<List<BookingResponseDTO>>.Ok(
            bookings ?? new List<BookingResponseDTO>());
    }

    // DELETE: api/bookings/5
    public async Task<ApiResult> CancelBookingAsync(int id)
    {
        var response = await SendAsync(() => _httpClient.DeleteAsync($"api/bookings/{id}"));

        if (!response.IsSuccessStatusCode)
        {
            return ApiResult.Fail(
                await ReadErrorAsync(response), (int)response.StatusCode);
        }

        return ApiResult.Ok();
    }
}
