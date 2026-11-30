using System.Net;
using System.Net.Http.Json;
using CinemaTicketBooking.Application.Features.ShowTimes.Queries;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Infrastructure.Persistence;
using CinemaTicketBooking.IntegrationTests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CinemaTicketBooking.IntegrationTests.Concurrency;

public class SeatLockingConcurrencyTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SeatLockingConcurrencyTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task LockSeat_WhenMultipleUsersAttemptConcurrently_ExactlyOneSucceeds()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var (showTime, seat) = await _factory.SeedShowTimeWithSeatsAsync();
        var lockRequestedAt = DateTimeOffset.UtcNow;

        // 5 concurrent users competing for the EXACT SAME seat
        const int concurrentUsersCount = 5;
        var users = Enumerable.Range(1, concurrentUsersCount)
            .Select(i =>
            {
                var userId = Guid.NewGuid();
                return (
                    UserId: userId,
                    Client: _factory.CreateClientWithAuth(userId, $"racer{i}@example.com")
                );
            })
            .ToList();

        // Act: All 5 racers trigger lock simultaneously
        var lockTasks = users.Select(async user =>
        {
            var response = await user.Client.PostAsJsonAsync(
                $"/api/showtimes/{showTime.Id}/seats/lock",
                new List<Guid> { seat.Id });

            return new
            {
                user.UserId,
                StatusCode = response.StatusCode,
                IsSuccess = response.IsSuccessStatusCode
            };
        }).ToList();

        var results = await Task.WhenAll(lockTasks);

        // Assert
        var successfulLocks = results.Where(r => r.IsSuccess).ToList();
        var failedLocks = results.Where(r => !r.IsSuccess).ToList();

        // CRITICAL RACE CONDITION VERIFICATION:
        // Exactly ONE user must succeed (HTTP 204 NoContent)
        successfulLocks.Should().HaveCount(1, "only 1 user can successfully lock the seat");

        // The remaining 4 competitors must be rejected (400 Bad Request / 409 Conflict)
        failedLocks.Should().HaveCount(concurrentUsersCount - 1);
        failedLocks.Should().AllSatisfy(f => f.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Conflict));

        // Database verification: verify actual state in SQL Server
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var lockedSeatInDb = await db.ShowTimeSeats.AsNoTracking().FirstAsync(s => s.Id == seat.Id);
        lockedSeatInDb.Status.Should().Be(ShowTimeSeatStatus.Locked);
        lockedSeatInDb.LockedBy.Should().Be(successfulLocks.Single().UserId);
        lockedSeatInDb.LockedUntil.Should()
            .BeOnOrAfter(lockRequestedAt.AddMinutes(CustomWebApplicationFactory.TestSeatSelectionHoldMinutes));
        lockedSeatInDb.LockedUntil.Should()
            .BeBefore(DateTimeOffset.UtcNow.AddMinutes(CustomWebApplicationFactory.TestSeatSelectionHoldMinutes));
        lockedSeatInDb.RowVersion.Should().NotBeNull();
    }

    [Fact]
    public async Task LockSeat_DoesNotPrematurelyBlock_WhenUserSelectsSeatsProgressively()
    {
        // Arrange: User selects A1, then A4 without being blocked during selection
        await _factory.ResetDatabaseAsync();
        var (showTime, _) = await _factory.SeedShowTimeWithSeatsAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var seats = await db.ShowTimeSeats
            .Where(s => s.ShowTimeId == showTime.Id && s.Row == 1)
            .OrderBy(s => s.Column)
            .ToListAsync();

        var client = _factory.CreateClientWithAuth(Guid.NewGuid(), "progressive_picker@example.com");

        // Act: Lock seat A1 (col 1)
        var response1 = await client.PostAsJsonAsync(
            $"/api/showtimes/{showTime.Id}/seats/lock",
            new List<Guid> { seats[0].Id });

        // Lock seat A4 (col 4) - temporarily non-contiguous while picking
        var response2 = await client.PostAsJsonAsync(
            $"/api/showtimes/{showTime.Id}/seats/lock",
            new List<Guid> { seats[3].Id });

        // Assert: Both locks succeed without throwing validation errors
        response1.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response2.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ValidateSeatSelection_WhenSelectionLeavesOrphanSeat_ShouldReturnInvalid()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var (showTime, _) = await _factory.SeedShowTimeWithSeatsAsync();

        // Row 1 has A1(col 1), A2(col 2), A3(col 3), A4(col 4)
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var middleSeats = await db.ShowTimeSeats
            .Where(s => s.ShowTimeId == showTime.Id && s.Row == 1 && (s.Column == 2 || s.Column == 3))
            .Select(s => s.Id)
            .ToListAsync();

        var client = _factory.CreateClientWithAuth(Guid.NewGuid(), "orphan_tester@example.com");

        // Act: User checks validation before payment for A2 and A3 (middle seats), leaving A1 and A4 as orphans
        var response = await client.PostAsJsonAsync(
            $"/api/showtimes/{showTime.Id}/seats/validate-selection",
            middleSeats);

        // Assert: Endpoint returns 200 OK with isValid = false
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SeatValidationResultDto>();
        result.Should().NotBeNull();
        result!.IsValid.Should().BeFalse();
        result.Message.Should().Contain("leaves an isolated single seat");
    }

    [Fact]
    public async Task ValidateSeatSelection_WhenSelectionHasGapInSameRow_ShouldReturnInvalid()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var (showTime, _) = await _factory.SeedShowTimeWithSeatsAsync();

        // Row 1 has A1(col 1), A2(col 2), A3(col 3), A4(col 4)
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var gapSeats = await db.ShowTimeSeats
            .Where(s => s.ShowTimeId == showTime.Id && s.Row == 1 && (s.Column == 1 || s.Column == 3))
            .Select(s => s.Id)
            .ToListAsync();

        var client = _factory.CreateClientWithAuth(Guid.NewGuid(), "gap_tester@example.com");

        // Act: User checks validation before payment for A1 and A3 (skipping A2)
        var response = await client.PostAsJsonAsync(
            $"/api/showtimes/{showTime.Id}/seats/validate-selection",
            gapSeats);

        // Assert: Endpoint returns 200 OK with isValid = false
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SeatValidationResultDto>();
        result.Should().NotBeNull();
        result!.IsValid.Should().BeFalse();
        result.Message.Should().Contain("must be contiguous");
        result.Message.Should().Contain("gap between 'A1' and 'A3'");
    }

    [Fact]
    public async Task ValidateSeatSelection_WhenSelectionIsValid_ShouldReturnValid()
    {
        // Arrange
        await _factory.ResetDatabaseAsync();
        var (showTime, _) = await _factory.SeedShowTimeWithSeatsAsync();

        // Row 1 has A1(col 1), A2(col 2), A3(col 3), A4(col 4)
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Choose all 4 seats in row 1: A1, A2, A3, A4 (no gaps, no orphan seats)
        var allRow1Seats = await db.ShowTimeSeats
            .Where(s => s.ShowTimeId == showTime.Id && s.Row == 1)
            .OrderBy(s => s.Column)
            .Select(s => s.Id)
            .ToListAsync();

        var client = _factory.CreateClientWithAuth(Guid.NewGuid(), "valid_tester@example.com");

        // Act: User checks validation for all 4 seats
        var response = await client.PostAsJsonAsync(
            $"/api/showtimes/{showTime.Id}/seats/validate-selection",
            allRow1Seats);

        // Assert: Endpoint returns 200 OK with isValid = true
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SeatValidationResultDto>();
        result.Should().NotBeNull();
        result!.IsValid.Should().BeTrue();
        result.Message.Should().Be("Seat selection is valid.");
    }
}
