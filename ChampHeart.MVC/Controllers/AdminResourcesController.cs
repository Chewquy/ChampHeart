using ChampHeart.MVC.DTOs;
using ChampHeart.MVC.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChampHeart.MVC.Controllers;

[Authorize(Roles = "Admin")]
public class AdminResourcesController : Controller
{
    private readonly IAdminResourceApiService _adminResourceApiService;

    public AdminResourcesController(IAdminResourceApiService adminResourceApiService)
    {
        _adminResourceApiService = adminResourceApiService;
    }

    // GET: /AdminResources
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var result = await _adminResourceApiService.GetAllResourcesAsync();

        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return View(new List<ResourceResponseDTO>());
        }

        var resources = (result.Data ?? new List<ResourceResponseDTO>())
            .OrderBy(r => r.Category)
            .ThenBy(r => r.Name)
            .ToList();

        return View(resources);
    }

    // GET: /AdminResources/Add
    [HttpGet]
    public async Task<IActionResult> Add()
    {
        await LoadCategoriesAsync();
        return View(new CreateResourceDTO());
    }

    // POST: /AdminResources/Add
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(CreateResourceDTO resource)
    {
        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View(resource);
        }

        var result = await _adminResourceApiService.CreateResourceAsync(resource);

        if (!result.Success)
        {
            ModelState.AddModelError("", result.ErrorMessage);
            await LoadCategoriesAsync();
            return View(resource);
        }

        TempData["SuccessMessage"] = $"{resource.Name} was added.";
        return RedirectToAction("Index");
    }

    // GET: /AdminResources/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _adminResourceApiService.GetResourceByIdAsync(id);

        if (!result.Success || result.Data == null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction("Index");
        }

        var resource = new UpdateResourceDTO
        {
            Name = result.Data.Name,
            Category = result.Data.Category,
            Description = result.Data.Description,
            Capacity = result.Data.Capacity,
            IsActive = result.Data.IsActive
        };

        ViewBag.ResourceId = id;
        await LoadCategoriesAsync();
        return View(resource);
    }

    // POST: /AdminResources/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateResourceDTO resource)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.ResourceId = id;
            await LoadCategoriesAsync();
            return View(resource);
        }

        var result = await _adminResourceApiService.UpdateResourceAsync(id, resource);

        if (!result.Success)
        {
            ModelState.AddModelError("", result.ErrorMessage);
            ViewBag.ResourceId = id;
            await LoadCategoriesAsync();
            return View(resource);
        }

        TempData["SuccessMessage"] = $"{resource.Name} was updated.";
        return RedirectToAction("Index");
    }

    // GET: /AdminResources/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _adminResourceApiService.GetResourceByIdAsync(id);

        if (!result.Success || result.Data == null)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction("Index");
        }

        return View(result.Data);
    }

    // POST: /AdminResources/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, ResourceResponseDTO resource)
    {
        var result = await _adminResourceApiService.DeleteResourceAsync(id);

        if (result.Success)
        {
            TempData["SuccessMessage"] = $"{resource.Name} was deleted and is no longer available to members.";
        }
        else
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
        }

        return RedirectToAction("Index");
    }

    // Existing categories, suggested in the category field
    private async Task LoadCategoriesAsync()
    {
        var result = await _adminResourceApiService.GetAllResourcesAsync();

        ViewBag.Categories = (result.Data ?? new List<ResourceResponseDTO>())
            .Select(r => r.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToList();
    }
}
