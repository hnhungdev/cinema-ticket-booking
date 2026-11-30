using CinemaTicketBooking.Domain.Constants;
using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;

namespace CinemaTicketBooking.UnitTests.Common;

public static class TestDataFactory
{
    public static Movie CreateMovie(
        string name = "Inception",
        int duration = 148,
        DateOnly? releaseDate = null,
        DateOnly? endDate = null,
        MovieGenre genre = MovieGenre.SciFi)
    {
        var release = releaseDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));
        var end = endDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));

        return Movie.Create(
            name,
            "A mind-bending thriller",
            "https://example.com/poster.jpg",
            "Warner Bros",
            "Christopher Nolan",
            "https://youtube.com/trailer",
            duration,
            genre,
            release,
            end);
    }

    public static Screen CreateScreen(
        Guid? cinemaId = null,
        string code = "SCREEN-01",
        ScreenType type = ScreenType.TwoD,
        string? seatMap = null)
    {
        var cid = cinemaId ?? Guid.NewGuid();
        // Default 2 rows x 3 columns seat map: Row 1 Regular, Row 2 VIP
        var map = seatMap ?? "[[1,1,1],[2,2,2]]";

        return Screen.Create(cid, code, map, type);
    }

    public static Screen CreateScreenWithSweetBox(
        Guid? cinemaId = null,
        string code = "SCREEN-SWEETBOX",
        ScreenType type = ScreenType.TwoD)
    {
        var cid = cinemaId ?? Guid.NewGuid();
        // Row 1: Regular, Regular, Empty, Row 2: SweetBox (3), SweetBoxGap (4), Empty (0)
        var map = "[[1,1,0],[3,4,0]]";

        return Screen.Create(cid, code, map, type);
    }

    public static IReadOnlyCollection<PricingPolicy> CreatePricingPolicies(
        Guid? cinemaId = null,
        decimal basePrice = 80_000m,
        decimal weekendCoefficient = 1.2m)
    {
        var cid = cinemaId ?? Guid.NewGuid();

        var screenCoefficients = new Dictionary<ScreenType, decimal>
        {
            [ScreenType.TwoD] = 1.0m,
            [ScreenType.ThreeD] = 1.3m,
            [ScreenType.IMAX] = 1.5m
        };

        var seatCoefficients = new Dictionary<SeatType, decimal>
        {
            [SeatType.Regular] = 1.0m,
            [SeatType.VIP] = 1.25m,
            [SeatType.SweetBox] = 2.0m
        };

        return PricingPolicy.CreateForCinema(
            cid,
            basePrice,
            weekendCoefficient,
            screenCoefficients,
            seatCoefficients);
    }

    public static ShowTime CreateShowTime(
        Movie? movie = null,
        Screen? screen = null,
        DateTimeOffset? startAt = null,
        IReadOnlyCollection<PricingPolicy>? policies = null)
    {
        var m = movie ?? CreateMovie();
        var s = screen ?? CreateScreen();
        var start = startAt ?? DateTimeOffset.UtcNow.AddDays(2);
        var p = policies ?? CreatePricingPolicies(s.CinemaId);

        return ShowTime.Create(m, s, start, p);
    }

    public static Concession CreateConcession(
        string name = "Popcorn Sweet Large",
        decimal price = 55_000m,
        string imageUrl = "https://example.com/popcorn.jpg")
    {
        return Concession.Create(name, price, imageUrl);
    }
}
