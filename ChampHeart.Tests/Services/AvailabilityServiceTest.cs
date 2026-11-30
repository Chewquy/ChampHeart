
using ChampHeart.API.Models;
using ChampHeart.API.Services;
using ChampHeart.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChampHeart.Tests.Services;

public class AvailabilityServiceTests
{
    private static DateOnly FutureDate()
    {
        return DateOnly.FromDateTime(
            DateTime.UtcNow.AddDays(10));
    }

    private static async Task AddBookingAsync(
        TestDatabase db,
        BookingStatus status,
        DateTime start,
        DateTime end,
        int resourceId = 1)
    {
        var booking = TestDataFactory.CreateBooking(
            status: status,
            resourceId: resourceId,
            startTime: start,
            endTime: end);

        db.Context.Bookings.Add(booking);
        await db.Context.SaveChangesAsync();
    }

    // TEST 1: Empty schedule has 16 available slots
    [Fact]
    public async Task GetAvailability_NoBookings_AllSlotsAvailable()
    {
        using var db = new TestDatabase();
        var service = new AvailabilityService(db.Context);

        var slots = await service.GetAvailabilityAsync(
            1, FutureDate());

        Assert.Equal(16, slots.Count);
        Assert.All(slots, s => Assert.True(s.IsAvailable));
    }

    // TEST 2: Approved bookings block overlapping slots
    [Fact]
    public async Task GetAvailability_ApprovedBooking_BlocksSlots()
    {
        using var db = new TestDatabase();
        var service = new AvailabilityService(db.Context);

        var date = FutureDate();
        var slots = await service.GetAvailabilityAsync(1, date);

        await AddBookingAsync(
            db,
            BookingStatus.Approved,
            slots[0].StartTime,
            slots[1].EndTime);

        var result = await service.GetAvailabilityAsync(1, date);

        Assert.False(result[0].IsAvailable);
        Assert.False(result[1].IsAvailable);
        Assert.True(result[2].IsAvailable);
    }

    // TESTS 3-5: Non-approved bookings don't block slots
    [Theory]
    [InlineData(BookingStatus.Pending)]
    [InlineData(BookingStatus.Rejected)]
    [InlineData(BookingStatus.Cancelled)]
    public async Task GetAvailability_NonApprovedBooking_DoesNotBlock(
        BookingStatus status)
    {
        using var db = new TestDatabase();
        var service = new AvailabilityService(db.Context);

        var date = FutureDate();
        var slots = await service.GetAvailabilityAsync(1, date);

        await AddBookingAsync(
            db,
            status,
            slots[0].StartTime,
            slots[0].EndTime);

        var result = await service.GetAvailabilityAsync(1, date);

        Assert.True(result[0].IsAvailable);
    }

    // TEST 6: Another resource's booking doesn't block
    [Fact]
    public async Task GetAvailability_DifferentResource_DoesNotBlock()
    {
        using var db = new TestDatabase();
        var service = new AvailabilityService(db.Context);

        var date = FutureDate();
        var slots = await service.GetAvailabilityAsync(1, date);

        await AddBookingAsync(
            db,
            BookingStatus.Approved,
            slots[0].StartTime,
            slots[0].EndTime,
            resourceId: 2);

        var result = await service.GetAvailabilityAsync(1, date);

        Assert.True(result[0].IsAvailable);
    }

    // TESTS 7-8: Missing or inactive resource
    [Theory]
    [InlineData(3)]
    [InlineData(999)]
    public async Task GetAvailability_InvalidResource_ThrowsNotFound(
        int resourceId)
    {
        using var db = new TestDatabase();
        var service = new AvailabilityService(db.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetAvailabilityAsync(
                resourceId, FutureDate()));
    }

    // TEST 9: Past appointments are unavailable
    [Fact]
    public async Task GetAvailability_PastDate_NoSlotsAvailable()
    {
        using var db = new TestDatabase();
        var service = new AvailabilityService(db.Context);

        var date = DateOnly.FromDateTime(
            DateTime.UtcNow.AddDays(-3));

        var result = await service.GetAvailabilityAsync(1, date);

        Assert.Equal(16, result.Count);
        Assert.All(result, s =>
            Assert.False(s.IsAvailable));
    }
}
