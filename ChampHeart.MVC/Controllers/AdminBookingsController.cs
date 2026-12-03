using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChampHeart.MVC.Controllers;

[Authorize(Roles = "Admin")]
public class AdminBookingsController : Controller
{
    private readonly IAdminBookingApiService _adminBookingApiService;

    public AdminBookingsController(IAdminBookingApiService adminBookingApiService)
    {
        _adminBookingApiService = adminBookingApiService;
    }

    // GET: /AdminBookings?status=Pending
    [HttpGet]
    public async Task<IActionResult> Index(string status = "Pending")
    {
        var result = await _adminBookingApiService.GetAllBookingsAsync();

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return View(new List<AdminBookingResponseDTO>());
        }

        var bookings = result.Data ?? new List<AdminBookingResponseDTO>();

        ViewBag.Status = status;
        ViewBag.PendingCount = bookings.Count(b => b.Status == "Pending");

        if (status != "All")
        {
            bookings = bookings.Where(b => b.Status == status).ToList();
        }

        // Pending requests: soonest first; history: most recent first
        bookings = status == "Pending"
            ? bookings.OrderBy(b => b.StartTime).ToList()
            : bookings.OrderByDescending(b => b.StartTime).ToList();

        return View(bookings);
    }

    // POST: /AdminBookings/Approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        // The API checks for overlapping approved bookings (conflict detection)
        var result = await _adminBookingApiService.ApproveBookingAsync(id);

        if (result.Success)
        {
            TempData["SuccessMessage"] = "Booking approved.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }

        return RedirectToAction("Index");
    }

    // POST: /AdminBookings/Reject/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var result = await _adminBookingApiService.RejectBookingAsync(id);

        if (result.Success)
        {
            TempData["SuccessMessage"] = "Booking rejected.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }

        return RedirectToAction("Index");
    }
}
