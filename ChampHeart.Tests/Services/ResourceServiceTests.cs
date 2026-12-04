using ChampHeart.API.Data.Repositories;
using ChampHeart.API.Data;
using ChampHeart.API.DTOs;
using ChampHeart.API.Models;
using ChampHeart.API.Services;
using ChampHeart.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChampHeart.Tests.Services;

public class ResourceServiceTests
{
    private static ResourceService CreateService(
        TestDatabase db)
    {
        var repository = new ResourceRepository(db.Context);

        return new ResourceService(repository);
    }

    private static CreateResourceDTO NewResource()
    {
        return new CreateResourceDTO
        {
            Name = "Physiotherapy Room 1",
            Category = "Physiotherapy",
            Description = "Room for rehabilitation.",
            Capacity = 1
        };
    }

    private static DateOnly FutureDate()
    {
        return DateOnly.FromDateTime(
            DateTime.UtcNow.AddDays(7));
    }

    private static DateTime ClinicTimeToUtc(
        DateOnly date, int hour, int minute = 0)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "America/Toronto");

        return TimeZoneInfo.ConvertTimeToUtc(
            date.ToDateTime(new TimeOnly(hour, minute)),
            timeZone);
    }


    [Fact]
    public async Task CreateResource_ValidRequest_CreatesResource()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var request = NewResource();

        var result = await service.CreateResourceAsync(request);

        Assert.True(result.Id > 0);
        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.Category, result.Category);
        Assert.Equal(request.Capacity, result.Capacity);

        Assert.True(await db.Context.Resources
            .AnyAsync(r => r.Id == result.Id));
    }

    [Fact]
    public async Task CreateResource_NewResource_IsActive()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.CreateResourceAsync(
            NewResource());

        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetResources_ReturnsOnlyActiveResources()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.GetResourcesAsync();

        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.True(r.IsActive));
    }

    [Fact]
    public async Task GetResourceById_ValidId_ReturnsResource()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.GetResourceByIdAsync(1);

        Assert.Equal(1, result.Id);
        Assert.Equal("Consultation Room 1", result.Name);
    }

    [Fact]
    public async Task GetResourceById_InvalidId_ThrowsException()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetResourceByIdAsync(999999));
    }

    [Fact]
    public async Task GetResources_SearchByName_ReturnsMatchingResources()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.GetResourcesAsync(
            search: "Nursing");

        Assert.Single(result);
        Assert.Equal("Nursing Room 1", result[0].Name);
    }

    [Fact]
    public async Task GetResources_FilterByCategory_ReturnsMatchingResources()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.GetResourcesAsync(
            category: "Nursing");

        Assert.Single(result);
        Assert.Equal("Nursing", result[0].Category);
    }

    [Fact]
    public async Task GetResources_CombinedFilters_ReturnsMatchingResources()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.GetResourcesAsync(
            search: "Room",
            category: "General Consultation");

        Assert.Single(result);
        Assert.Equal("Consultation Room 1", result[0].Name);
    }

    [Fact]
    public async Task GetResources_NoBookings_ReturnsAvailableResources()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.GetResourcesAsync(
            date: FutureDate());

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetResources_FullyBooked_ExcludesResource()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var date = FutureDate();

        db.Context.Bookings.Add(new Booking
        {
            ResourceId = 1,
            UserId = "member-1",
            StartTime = ClinicTimeToUtc(date, 9),
            EndTime = ClinicTimeToUtc(date, 17),
            Status = BookingStatus.Approved,
            CreatedAt = DateTime.UtcNow
        });

        await db.Context.SaveChangesAsync();

        var result = await service.GetResourcesAsync(
            date: date);

        Assert.DoesNotContain(result, r => r.Id == 1);
        Assert.Contains(result, r => r.Id == 2);
    }

    [Fact]
    public async Task GetResources_PartiallyBooked_IncludesResource()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var date = FutureDate();

        db.Context.Bookings.Add(new Booking
        {
            ResourceId = 1,
            UserId = "member-1",
            StartTime = ClinicTimeToUtc(date, 9),
            EndTime = ClinicTimeToUtc(date, 16, 30),
            Status = BookingStatus.Approved,
            CreatedAt = DateTime.UtcNow
        });

        await db.Context.SaveChangesAsync();

        var result = await service.GetResourcesAsync(
            date: date);

        Assert.Contains(result, r => r.Id == 1);
    }

    [Fact]
    public async Task GetResources_PendingBooking_DoesNotBlockAvailability()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var date = FutureDate();

        db.Context.Bookings.Add(new Booking
        {
            ResourceId = 1,
            UserId = "member-1",
            StartTime = ClinicTimeToUtc(date, 9),
            EndTime = ClinicTimeToUtc(date, 17),
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });

        await db.Context.SaveChangesAsync();

        var result = await service.GetResourcesAsync(
            date: date);

        Assert.Contains(result, r => r.Id == 1);
    }

    [Fact]
    public async Task UpdateResource_ValidRequest_UpdatesResource()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var request = new UpdateResourceDTO
        {
            Name = "Updated Consultation Room",
            Category = "General Consultation",
            Description = "Updated description.",
            Capacity = 2,
            IsActive = true
        };

        var result = await service.UpdateResourceAsync(
            1, request);

        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.Description, result.Description);
        Assert.Equal(2, result.Capacity);

        var saved = await db.Context.Resources
            .AsNoTracking()
            .SingleAsync(r => r.Id == 1);

        Assert.Equal(request.Name, saved.Name);
    }

    [Fact]
    public async Task UpdateResource_InvalidId_ThrowsException()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var request = new UpdateResourceDTO
        {
            Name = "Updated Room",
            Category = "Nursing",
            Capacity = 1,
            IsActive = true
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.UpdateResourceAsync(
                999999, request));
    }

    [Fact]
    public async Task DeleteResource_ValidId_SoftDeletesResource()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.DeleteResourceAsync(1);

        Assert.True(result);

        var resource = await db.Context.Resources
            .AsNoTracking()
            .SingleAsync(r => r.Id == 1);

        Assert.False(resource.IsActive);

        var memberResources =
            await service.GetResourcesAsync();

        Assert.DoesNotContain(
            memberResources, r => r.Id == 1);
    }

    [Fact]
    public async Task UpdateResource_InactiveResource_CanReactivate()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var request = new UpdateResourceDTO
        {
            Name = "Reopened Room",
            Category = "General Consultation",
            Description = "Available again.",
            Capacity = 1,
            IsActive = true
        };

        var result = await service.UpdateResourceAsync(
            3, request);

        Assert.True(result.IsActive);

        var resources = await service.GetResourcesAsync();

        Assert.Contains(resources, r => r.Id == 3);
    }

    [Fact]
    public async Task GetAdminResources_ReturnsAllResources()
    {
        using var db = new TestDatabase();
        var service = CreateService(db);

        var result = await service.GetAdminResourcesAsync();

        Assert.Equal(3, result.Count);
        Assert.Contains(result, r => !r.IsActive);
    }

    [Fact]
    public async Task ResourceSeeder_RunTwice_DoesNotDuplicateResources()
    {
        using var db = new TestDatabase();

        await ResourceSeeder.SeedAsync(db.Context);

        int firstCount = await db.Context.Resources
            .CountAsync();

        await ResourceSeeder.SeedAsync(db.Context);

        int secondCount = await db.Context.Resources
            .CountAsync();

        Assert.True(firstCount >= 25);
        Assert.Equal(firstCount, secondCount);
    }
}