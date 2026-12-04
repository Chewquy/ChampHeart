
using ChampHeart.API.DTOs;
using ChampHeart.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChampHeart.API.Controllers;

[ApiController]
[Route("api/resources")]
[Authorize(Roles = "Member,Admin")]
public class ResourcesController : ControllerBase
{
    private readonly IResourceService _resourceService;
    private readonly IAvailabilityService _availabilityService;

    public ResourcesController(
        IResourceService resourceService,
        IAvailabilityService availabilityService)
    {
        _resourceService = resourceService;
        _availabilityService = availabilityService;
    }

    // GET: api/resources
    [HttpGet]
    public async Task<ActionResult<List<ResourceResponseDTO>>>
        GetResources(
            [FromQuery] string? search = null,
            [FromQuery] string? category = null,
            [FromQuery] DateOnly? date = null)
    {
        var resources = await _resourceService
            .GetResourcesAsync(search, category, date);

        return Ok(resources);
    }

    // GET: api/resources/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ResourceResponseDTO>>
        GetResourceById(int id)
    {
        try
        {
            var resource = await _resourceService
                .GetResourceByIdAsync(id);

            return Ok(resource);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/resources/5/availability?date=2026-12-03
    [HttpGet("{id:int}/availability")]
    public async Task<ActionResult<List<AvailabilitySlotDTO>>>
        GetAvailability(
            int id,
            [FromQuery] DateOnly? date)
    {
        if (!date.HasValue)
        {
            return BadRequest(new
            {
                message = "An appointment date is required."
            });
        }

        try
        {
            var slots = await _availabilityService
                .GetAvailabilityAsync(id, date.Value);

            return Ok(slots);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
