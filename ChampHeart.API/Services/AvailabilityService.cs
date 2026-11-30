
using ChampHeart.API.Data;
using ChampHeart.API.DTOs;
using ChampHeart.API.Models;
using ChampHeart.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChampHeart.API.Services;

public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _context;

    private static readonly TimeZoneInfo ClinicTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById(
            "America/Toronto");

    public AvailabilityService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<AvailabilitySlotDTO>> GetAvailabilityAsync(
        int resourceId,
        DateOnly date)
    {
        // Verify the resource exists and is active.
        bool resourceExists = await _context.Resources
            .AnyAsync(r => r.Id == resourceId && r.IsActive);

        if (!resourceExists)
        {
            throw new KeyNotFoundException(
                "Resource not found or unavailable.");
        }

        // Clinic hours: 9:00 AM to 5:00 PM Toronto time.
        var openingLocal = date.ToDateTime(
            new TimeOnly(9, 0));

        var closingLocal = date.ToDateTime(
            new TimeOnly(17, 0));

        var openingUtc = TimeZoneInfo.ConvertTimeToUtc(
            openingLocal, ClinicTimeZone);

        var closingUtc = TimeZoneInfo.ConvertTimeToUtc(
            closingLocal, ClinicTimeZone);

        // Only Approved bookings block a slot.
        var approvedBookings = await _context.Bookings
            .AsNoTracking()
            .Where(b =>
                b.ResourceId == resourceId &&
                b.Status == BookingStatus.Approved &&
                b.StartTime < closingUtc &&
                b.EndTime > openingUtc)
            .Select(b => new
            {
                b.StartTime,
                b.EndTime
            })
            .ToListAsync();

        var slots = new List<AvailabilitySlotDTO>();

        var now = DateTime.UtcNow;

        // Generate 30-minute appointment slots.
        for (var start = openingUtc;
             start.AddMinutes(30) <= closingUtc;
             start = start.AddMinutes(30))
        {
            var end = start.AddMinutes(30);

            bool hasConflict = approvedBookings.Any(b =>
                b.StartTime < end &&
                start < b.EndTime);

            slots.Add(new AvailabilitySlotDTO
            {
                StartTime = start,
                EndTime = end,
                IsAvailable =
                    start > now && !hasConflict
            });
        }

        return slots;
    }
}
