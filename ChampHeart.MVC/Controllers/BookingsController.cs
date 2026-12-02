using System.Globalization;
using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;
using ChampHeart.MVC.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChampHeart.MVC.Controllers;

[Authorize]
public class BookingsController : Controller
{
    private readonly IBookingApiService _bookingApiService;
    private readonly IResourceApiService _resourceApiService;

    public BookingsController(
        IBookingApiService bookingApiService,
        IResourceApiService resourceApiService)
    {
        _bookingApiService = bookingApiService;
        _resourceApiService = resourceApiService;
    }

    // GET: /Bookings
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var result = await _bookingApiService.GetMyBookingsAsync();

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return View(new List<BookingResponseDTO>());
        }

        return View(result.Data);
    }

    // GET: /Bookings/Create?resourceId=5&start=2026-12-03T14:00:00Z
    [HttpGet]
    public async Task<IActionResult> Create(int resourceId, string? start)
    {
        if (!TryParseStart(start, out var startUtc))
        {
            TempData["ErrorMessage"] = "Please choose a time slot.";
            return RedirectToAction("Details", "Resources", new { id = resourceId });
        }

        var resourceResult = await _resourceApiService.GetResourceByIdAsync(resourceId);

        if (!resourceResult.Success || resourceResult.Data == null)
        {
            TempData["ErrorMessage"] = resourceResult.ErrorMessage;
            return RedirectToAction("Index", "Resources");
        }

        var model = new BookingCreateViewModel
        {
            ResourceId = resourceId,
            ResourceName = resourceResult.Data.Name,
            Start = startUtc.ToString("o"),
            LocalStart = ClinicTime.ToLocal(startUtc.UtcDateTime)
        };

        return View(model);
    }

    // POST: /Bookings/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingCreateViewModel model)
    {
        if (!TryParseStart(model.Start, out var startUtc))
        {
            ModelState.AddModelError(nameof(model.Start), "Please choose a time slot.");
        }
        else
        {
            model.LocalStart = ClinicTime.ToLocal(startUtc.UtcDateTime);

            if (model.DurationMinutes != 30 && model.DurationMinutes != 60)
            {
                ModelState.AddModelError(nameof(model.DurationMinutes),
                    "Appointments are 30 or 60 minutes.");
            }

            // The clinic closes at 17:00
            var localEnd = model.LocalStart.AddMinutes(model.DurationMinutes);

            if (localEnd.TimeOfDay > new TimeSpan(17, 0, 0) || localEnd.Date != model.LocalStart.Date)
            {
                ModelState.AddModelError(nameof(model.DurationMinutes),
                    "The appointment must end by 17:00.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _bookingApiService.CreateBookingAsync(new CreateBookingDTO
        {
            ResourceId = model.ResourceId,
            StartTime = startUtc,
            EndTime = startUtc.AddMinutes(model.DurationMinutes)
        });

        if (!result.Success)
        {
            ModelState.AddModelError("", result.ErrorMessage);
            return View(model);
        }

        TempData["SuccessMessage"] =
            $"Your booking for {model.ResourceName} on {model.LocalStart:MMMM d} at {model.LocalStart:HH:mm} was sent and is pending approval.";

        return RedirectToAction("Index");
    }

    // POST: /Bookings/Cancel/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        // The API enforces the rules: owner only, at least 24 hours before the appointment
        var result = await _bookingApiService.CancelBookingAsync(id);

        if (result.Success)
        {
            TempData["SuccessMessage"] = "Your booking was cancelled.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }

        return RedirectToAction("Index");
    }

    // Read the UTC start time passed from the availability page
    private static bool TryParseStart(string? start, out DateTimeOffset startUtc)
    {
        startUtc = default;

        if (string.IsNullOrWhiteSpace(start))
        {
            return false;
        }

        if (!DateTimeOffset.TryParse(start, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var parsed))
        {
            return false;
        }

        startUtc = parsed.ToUniversalTime();
        return true;
    }
}
