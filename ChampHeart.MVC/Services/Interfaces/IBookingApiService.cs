using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;

namespace ChampHeart.MVC.Services.Interfaces;

public interface IBookingApiService
{
    Task<ApiResult<BookingResponseDTO>> CreateBookingAsync(CreateBookingDTO request);

    Task<ApiResult<List<BookingResponseDTO>>> GetMyBookingsAsync();

    Task<ApiResult> CancelBookingAsync(int id);
}
