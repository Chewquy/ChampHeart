using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Models;
using ChampHeart.MVC.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChampHeart.MVC.Controllers;

[Authorize]
public class ResourcesController : Controller
{
    private readonly IResourceApiService _resourceApiService;

    public ResourcesController(IResourceApiService resourceApiService)
    {
        _resourceApiService = resourceApiService;
    }

    // GET /Resources?search=&category=&date=
    // Show services instead of individual rooms.
    [HttpGet]
    public async Task<IActionResult> Index(ResourceListViewModel model)
    {
        if (model.Date.HasValue && model.Date.Value < ClinicTime.Today())
        {
            ModelState.AddModelError(nameof(model.Date), "Please select today or a future date.");
            model.Date = null;
        }

        // Always load the catalogue without the room-name filter.
        var allResult = await _resourceApiService.GetResourcesAsync(null, null, null);
        if (!allResult.Success)
        {
            TempData["ErrorMessage"] = allResult.ErrorMessage;
            return View(model);
        }

        var all = allResult.Data ?? new List<ResourceResponseDTO>();
        model.Categories = all.Select(r => r.Category)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c)
            .ToList();

        // The existing API's date filter returns only rooms with at least one free slot.
        var resourcesForCards = all;
        if (model.Date.HasValue)
        {
            var filtered = await _resourceApiService.GetResourcesAsync(null, null, model.Date);
            if (!filtered.Success)
            {
                TempData["ErrorMessage"] = filtered.ErrorMessage;
                return View(model);
            }
            resourcesForCards = filtered.Data ?? new List<ResourceResponseDTO>();
        }

        model.Resources = resourcesForCards;
        model.Services = resourcesForCards
            .GroupBy(r => r.Category, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ServiceCardViewModel
            {
                Category = g.Key,
                ResourceCount = g.Count()
            })
            .Where(s => string.IsNullOrWhiteSpace(model.Category)
                || s.Category.Equals(model.Category, StringComparison.OrdinalIgnoreCase))
            .Where(s => string.IsNullOrWhiteSpace(model.Search)
                || s.Title.Contains(model.Search.Trim(), StringComparison.OrdinalIgnoreCase)
                || s.Description.Contains(model.Search.Trim(), StringComparison.OrdinalIgnoreCase)
                || s.Category.Contains(model.Search.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.Category == "General Consultation" ? 0 :
                          s.Category == "Nursing" ? 1 :
                          s.Category == "Mental Health" ? 2 :
                          s.Category == "Physiotherapy" ? 3 :
                          s.Category == "Nutrition" ? 4 : 5)
            .ThenBy(s => s.Title)
            .ToList();

        return View(model);
    }

    // GET /Resources/Service?category=Mental%20Health&date=2026-12-11
    // Merge time slots across all active rooms in the selected service.
    [HttpGet]
    public async Task<IActionResult> Service(string? category, DateOnly? date)
    {
        if (string.IsNullOrWhiteSpace(category))
            return RedirectToAction(nameof(Index));

        var selectedDate = date.GetValueOrDefault(ClinicTime.Today());
        if (selectedDate < ClinicTime.Today())
            selectedDate = ClinicTime.Today();

        var result = await _resourceApiService.GetResourcesAsync(null, category, null);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        var rooms = (result.Data ?? new List<ResourceResponseDTO>())
            .Where(r => r.IsActive && r.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => r.Id)
            .ToList();

        if (rooms.Count == 0)
        {
            TempData["ErrorMessage"] = "This service is currently unavailable.";
            return RedirectToAction(nameof(Index));
        }

        var model = new ServiceDetailsViewModel
        {
            Category = rooms[0].Category,
            Date = selectedDate,
            ResourceCount = rooms.Count
        };

        // Availability queries are read-only and may execute in parallel.
        var lookups = await Task.WhenAll(rooms.Select(async room => new
        {
            ResourceId = room.Id,
            Result = await _resourceApiService.GetAvailabilityAsync(room.Id, selectedDate)
        }));

        model.HadAvailabilityErrors = lookups.Any(x => !x.Result.Success);

        // Group identical start times across rooms; show each appointment time once.
        var groups = lookups
            .Where(x => x.Result.Success && x.Result.Data != null)
            .SelectMany(x => x.Result.Data!.Select(slot => new
            {
                x.ResourceId,
                Slot = slot
            }))
            .GroupBy(x => x.Slot.StartTime)
            .OrderBy(g => g.Key)
            .ToList();

        var slotIndex = 0;
        foreach (var group in groups)
        {
            var options = group
                .Where(x => x.Slot.IsAvailable)
                .OrderBy(x => x.ResourceId)
                .ToList();

            // Distribute choices across rooms, instead of always assigning Room 1.
            var chosen = options.Count > 0
                ? options[slotIndex % options.Count]
                : null;

            var first = group.First().Slot;
            model.Slots.Add(new ServiceSlotViewModel
            {
                StartTimeUtc = first.StartTime,
                EndTimeUtc = first.EndTime,
                IsAvailable = chosen != null,
                ResourceId = chosen?.ResourceId
            });
            slotIndex++;
        }

        return View("Details", model);
    }

    // Compatibility for existing links: /Resources/Details/5?date=...
    [HttpGet]
    public async Task<IActionResult> Details(int id, DateOnly? date)
    {
        var resource = await _resourceApiService.GetResourceByIdAsync(id);
        if (!resource.Success || resource.Data == null)
        {
            TempData["ErrorMessage"] = resource.ErrorMessage ?? "Service not found.";
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction(nameof(Service), new
        {
            category = resource.Data.Category,
            date = date?.ToString("yyyy-MM-dd")
        });
    }
}
