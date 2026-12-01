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
        if (model.Date.HasValue && model.Date.Value < DateOnly.FromDateTime(DateTime.Today))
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
}
