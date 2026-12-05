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

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var result = await _bookingApiService.GetMyBookingsAsync();
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return View(new List<BookingResponseDTO>());
        }
        return View(result.Data ?? new List<BookingResponseDTO>());
    }

    // The service page still passes an internal room ID. The student never sees it.
    // GET /Bookings/Create?resourceId=5&start=2026-12-10T14:00:00Z
    [HttpGet]
    public async Task<IActionResult> Create(int resourceId, string? start)
    {
        if (!TryParseStart(start, out var startUtc))
        {
            TempData["ErrorMessage"] = "Please choose an appointment time.";
            return RedirectToAction("Index", "Resources");
        }

        var resourceResult = await _resourceApiService.GetResourceByIdAsync(resourceId);
        if (!resourceResult.Success || resourceResult.Data == null)
        {
            TempData["ErrorMessage"] = resourceResult.ErrorMessage ?? "Service not found.";
            return RedirectToAction("Index", "Resources");
        }

        var category = resourceResult.Data.Category;
        if (!IsClinicSlot(startUtc, 30))
        {
            TempData["ErrorMessage"] = "This appointment time is no longer valid.";
            return RedirectToService(category, startUtc);
        }

        var choices = await FindRoomOptionsAsync(category, startUtc);
        if (!choices.CouldLoad || choices.ThirtyMinuteRooms.Count == 0)
        {
            TempData["ErrorMessage"] = choices.CouldLoad
                ? "This time is no longer available. Please select another time."
                : "Unable to check availability. Please try again.";
            return RedirectToService(category, startUtc);
        }

        return View(new BookingCreateViewModel
        {
            ResourceId = resourceId,
            ResourceName = ServiceCatalog.Title(category),
            Start = startUtc.ToString("o", CultureInfo.InvariantCulture),
            LocalStart = ClinicTime.ToLocal(startUtc.UtcDateTime),
            DurationMinutes = 30,
            CanBook30Minutes = true,
            CanBook60Minutes = choices.SixtyMinuteRooms.Count > 0
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingCreateViewModel model)
    {
        // Never trust ResourceName or room availability supplied by a browser.
        var resourceResult = await _resourceApiService.GetResourceByIdAsync(model.ResourceId);
        if (!resourceResult.Success || resourceResult.Data == null)
        {
            TempData["ErrorMessage"] = "The selected service is no longer available.";
            return RedirectToAction("Index", "Resources");
        }

        var category = resourceResult.Data.Category;
        model.ResourceName = ServiceCatalog.Title(category);

        if (!TryParseStart(model.Start, out var startUtc))
        {
            ModelState.AddModelError(nameof(model.Start), "Please choose a valid appointment time.");
            return View(model);
        }

        model.LocalStart = ClinicTime.ToLocal(startUtc.UtcDateTime);
        model.Start = startUtc.ToString("o", CultureInfo.InvariantCulture);

        if (model.DurationMinutes is not (30 or 60))
            ModelState.AddModelError(nameof(model.DurationMinutes), "Choose 30 or 60 minutes.");
        else if (!IsClinicSlot(startUtc, model.DurationMinutes))
            ModelState.AddModelError(nameof(model.Start), "Choose a future time within clinic hours (9 AM–5 PM). ");

        if (!ModelState.IsValid)
        {
            await RefreshDurationChoicesAsync(model, category, startUtc);
            return View(model);
        }

        // Recheck every candidate room on POST, including the second slot for 60 min.
        // This also allows the clinic to choose another room when the initially suggested one is busy.
        var choices = await FindRoomOptionsAsync(category, startUtc);
        if (!choices.CouldLoad)
        {
            ModelState.AddModelError("", "The clinic availability service is temporarily unavailable. Please try again.");
            return View(model);
        }

        model.CanBook30Minutes = choices.ThirtyMinuteRooms.Count > 0;
        model.CanBook60Minutes = choices.SixtyMinuteRooms.Count > 0;

        var eligibleRooms = model.DurationMinutes == 60
            ? choices.SixtyMinuteRooms
            : choices.ThirtyMinuteRooms;

        if (eligibleRooms.Count == 0)
        {
            ModelState.AddModelError("", "That appointment length is no longer available at this time. Choose a different length or time.");
            return View(model);
        }

        // Prefer the previously selected room, but choose another in the same category if necessary.
        var selectedRoomId = eligibleRooms.Contains(model.ResourceId)
            ? model.ResourceId
            : eligibleRooms[0];

        var result = await _bookingApiService.CreateBookingAsync(new CreateBookingDTO
        {
            ResourceId = selectedRoomId,
            StartTime = startUtc,
            EndTime = startUtc.AddMinutes(model.DurationMinutes)
        });

        if (!result.Success)
        {
            ModelState.AddModelError("", result.ErrorMessage);
            return View(model);
        }

        TempData["SuccessMessage"] =
            $"Your {model.ResourceName} appointment on {model.LocalStart:MMMM d} at {model.LocalStart:HH:mm} was requested and is pending clinic approval.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _bookingApiService.CancelBookingAsync(id);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success
            ? "Your appointment was cancelled."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    private RedirectToActionResult RedirectToService(string category, DateTimeOffset startUtc) =>
        RedirectToAction("Service", "Resources", new
        {
            category,
            date = DateOnly.FromDateTime(ClinicTime.ToLocal(startUtc.UtcDateTime))
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        });

    private async Task RefreshDurationChoicesAsync(
        BookingCreateViewModel model, string category, DateTimeOffset startUtc)
    {
        if (!IsClinicSlot(startUtc, 30)) return;
        var choices = await FindRoomOptionsAsync(category, startUtc);
        model.CanBook30Minutes = choices.CouldLoad && choices.ThirtyMinuteRooms.Count > 0;
        model.CanBook60Minutes = choices.CouldLoad && choices.SixtyMinuteRooms.Count > 0;
    }

    private async Task<RoomOptions> FindRoomOptionsAsync(string category, DateTimeOffset startUtc)
    {
        var result = await _resourceApiService.GetResourcesAsync(null, category, null);
        if (!result.Success || result.Data == null) return new RoomOptions(false);

        var date = DateOnly.FromDateTime(ClinicTime.ToLocal(startUtc.UtcDateTime));
        var rooms = result.Data
            .Where(r => r.IsActive && string.Equals(r.Category, category, StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r.Id)
            .ToList();

        var choices = new RoomOptions(true);
        if (rooms.Count == 0) return choices;

        // An error in one room does not conceal verified slots in another room.
        var lookups = await Task.WhenAll(rooms.Select(async room => new
        {
            room.Id,
            Response = await _resourceApiService.GetAvailabilityAsync(room.Id, date)
        }));

        // If every lookup failed, don't suggest that the date is fully booked.
        if (lookups.All(x => !x.Response.Success)) return new RoomOptions(false);

        var start = startUtc.UtcDateTime;
        foreach (var lookup in lookups.Where(x => x.Response.Success && x.Response.Data != null))
        {
            var available = lookup.Response.Data!
                .Where(s => s.IsAvailable)
                .Select(s => DateTime.SpecifyKind(s.StartTime, DateTimeKind.Utc))
                .ToHashSet();

            if (!available.Contains(start)) continue;

            choices.ThirtyMinuteRooms.Add(lookup.Id);
            if (available.Contains(start.AddMinutes(30)))
                choices.SixtyMinuteRooms.Add(lookup.Id);
        }

        return choices;
    }

    private static bool IsClinicSlot(DateTimeOffset start, int minutes)
    {
        if (minutes is not (30 or 60) || start <= DateTimeOffset.UtcNow) return false;
        var local = ClinicTime.ToLocal(start.UtcDateTime);
        var opening = local.Date.AddHours(9);
        var closing = local.Date.AddHours(17);

        return local >= opening && local.AddMinutes(minutes) <= closing
            && (local.Minute is 0 or 30) && local.Second == 0 && local.Millisecond == 0;
    }

    private static bool TryParseStart(string? text, out DateTimeOffset value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var parsed)) return false;
        value = parsed.ToUniversalTime();
        return true;
    }

    private sealed class RoomOptions
    {
        public RoomOptions(bool couldLoad) => CouldLoad = couldLoad;
        public bool CouldLoad { get; }
        public List<int> ThirtyMinuteRooms { get; } = new();
        public List<int> SixtyMinuteRooms { get; } = new();
    }
}
