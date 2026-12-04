using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;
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

    // GET: /AdminBookings/Calendar?year=2026&month=12
    [HttpGet]
    public async Task<IActionResult> Calendar(int? year, int? month)
    {
        var today = ClinicTime.Today();
        var selectedYear = year ?? today.Year;
        var selectedMonth = month ?? today.Month;

        if (selectedMonth < 1 || selectedMonth > 12 || selectedYear < 2000 || selectedYear > 2100)
        {
            selectedYear = today.Year;
            selectedMonth = today.Month;
        }

        var firstOfMonth = new DateOnly(selectedYear, selectedMonth, 1);
        var lastOfMonth = firstOfMonth.AddMonths(1).AddDays(-1);

        var model = new CalendarViewModel
        {
            Month = firstOfMonth,
            GridStart = firstOfMonth.AddDays(-(int)firstOfMonth.DayOfWeek),
            GridEnd = lastOfMonth.AddDays(6 - (int)lastOfMonth.DayOfWeek)
        };

        var result = await _adminBookingApiService.GetCalendarAsync(model.GridStart, model.GridEnd);

        if (result.Success && result.Data != null)
        {
            // Only bookings that hold the resource are shown on the calendar
            model.Bookings = result.Data
                .Where(b => b.Status == "Approved" || b.Status == "Pending")
                .ToList();
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }

        return View(model);
    }
}
