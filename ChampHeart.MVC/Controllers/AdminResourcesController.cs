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
}
