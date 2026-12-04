using ChampHeart.API.Exceptions;
using ChampHeart.API.Models;
using ChampHeart.API.Services;
using ChampHeart.Tests.Helpers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChampHeart.Tests.Integration;

public class BookingConcurrencyTests
{
    [Fact]
    public async Task ApproveBooking_ConcurrentOverlap_OnlyOneCanBeApproved()
    {
        // The helper creates a unique SQL Server database and deletes it afterward.
        await using var db = await SqlServerTestDatabase.CreateAsync();

        // Repeat the simultaneous-request scenario to exercise different timings.
        for (var round = 0; round < 5; round++)
        {
            int firstId;
            int secondId;

            await using (var setupContext = db.CreateContext())
            {
                var start = DateTime.UtcNow.AddDays(7 + round);

                var first = new Booking
                {
                    ResourceId = db.ResourceId,
                    UserId = db.UserId,
                    StartTime = start,
                    EndTime = start.AddHours(2),
                    Status = BookingStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                var second = new Booking
                {
                    ResourceId = db.ResourceId,
                    UserId = db.UserId,
                    StartTime = start.AddHours(1),
                    EndTime = start.AddHours(3),
                    Status = BookingStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                setupContext.Bookings.AddRange(first, second);
                await setupContext.SaveChangesAsync();
                firstId = first.Id;
                secondId = second.Id;
            }

            // Two independent contexts represent two concurrent API requests.
            await using var context1 = db.CreateContext();
            await using var context2 = db.CreateContext();
            var service1 = new BookingService(context1);
            var service2 = new BookingService(context2);

            var startGate = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            var request1 = AttemptApprovalAsync(service1, firstId, startGate.Task);
            var request2 = AttemptApprovalAsync(service2, secondId, startGate.Task);

            // Release both operations at the same time.
            startGate.SetResult(true);
            var outcomes = await Task.WhenAll(request1, request2);

            // Exactly one attempt should succeed. The other should be rejected
            // or lose an SQL Server deadlock (error 1205).
            Assert.Equal(1, outcomes.Count(error => error is null));
            var failure = Assert.Single(outcomes.Where(error => error is not null));
            Assert.True(
                failure is BookingConflictException || IsSqlServerDeadlock(failure!),
                $"Unexpected failure: {failure}");

            // Verify persisted state using yet another independent context.
            await using var verifyContext = db.CreateContext();
            var savedBookings = await verifyContext.Bookings
                .AsNoTracking()
                .Where(b => b.Id == firstId || b.Id == secondId)
                .ToListAsync();

            Assert.Equal(2, savedBookings.Count);
            Assert.Single(savedBookings.Where(b => b.Status == BookingStatus.Approved));
            Assert.Single(savedBookings.Where(b => b.Status == BookingStatus.Pending));
        }
    }

    private static async Task<Exception?> AttemptApprovalAsync(
        BookingService service,
        int bookingId,
        Task startSignal)
    {
        await startSignal;

        try
        {
            await service.ApproveBookingAsync(bookingId);
            return null; // Success
        }
        catch (Exception exception)
        {
            return exception; // Captured so both attempts can be inspected
        }
    }

    private static bool IsSqlServerDeadlock(Exception exception)
    {
        for (Exception? current = exception;
             current != null;
             current = current.InnerException)
        {
            if (current is SqlException sqlError && sqlError.Number == 1205)
                return true;
        }

        return false;
    }
}
