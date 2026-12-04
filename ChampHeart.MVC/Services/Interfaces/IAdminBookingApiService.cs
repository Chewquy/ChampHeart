using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;

namespace ChampHeart.MVC.Services.Interfaces;

public interface IAdminBookingApiService
{
    Task<ApiResult<List<AdminBookingResponseDTO>>> GetAllBookingsAsync();

    Task<ApiResult> ApproveBookingAsync(int id);

    Task<ApiResult> RejectBookingAsync(int id);

    Task<ApiResult<List<AdminBookingResponseDTO>>> GetCalendarAsync(DateOnly from, DateOnly to);
}
