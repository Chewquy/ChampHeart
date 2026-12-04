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

    // GET: /Resources?search=&category=&date=
    [HttpGet]
    public async Task<IActionResult> Index(ResourceListViewModel model)
    {
        if (model.Date.HasValue && model.Date.Value < ClinicTime.Today())
        {
            ModelState.AddModelError(nameof(model.Date), "Please choose today or a future date.");
            model.Date = null;
        }

        var result = await _resourceApiService.GetResourcesAsync(
            model.Search, model.Category, model.Date);

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return View(model);
        }

        model.Resources = result.Data ?? new();

        // Fill the category dropdown from all active resources
        var allResult = await _resourceApiService.GetResourcesAsync(null, null, null);

        if (allResult.Success && allResult.Data != null)
        {
            model.Categories = allResult.Data
                .Select(r => r.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToList();
        }

        return View(model);
    }

    // GET: /Resources/Details/5?date=2026-12-03
    [HttpGet]
    public async Task<IActionResult> Details(int id, DateOnly? date)
    {
        var resourceResult = await _resourceApiService.GetResourceByIdAsync(id);

        if (!resourceResult.Success || resourceResult.Data == null)
        {
            TempData["ErrorMessage"] = resourceResult.ErrorMessage;
            return RedirectToAction("Index");
        }

        // Default to today, and never show past dates
        var selectedDate = date ?? ClinicTime.Today();

        if (selectedDate < ClinicTime.Today())
        {
            selectedDate = ClinicTime.Today();
        }

        var model = new ResourceDetailsViewModel
        {
            Resource = resourceResult.Data,
            Date = selectedDate
        };

        var slotsResult = await _resourceApiService.GetAvailabilityAsync(id, selectedDate);

        if (slotsResult.Success && slotsResult.Data != null)
        {
            model.Slots = slotsResult.Data;
        }
        else
        {
            TempData["ErrorMessage"] = slotsResult.ErrorMessage;
        }

        return View(model);
    }
}
