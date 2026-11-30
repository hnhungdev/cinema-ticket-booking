using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class PricingPolicyTests
{
    private readonly Guid _cinemaId = Guid.NewGuid();

    private Dictionary<ScreenType, decimal> GetValidScreenCoefficients() => new()
    {
        [ScreenType.TwoD] = 1.0m,
        [ScreenType.ThreeD] = 1.3m,
        [ScreenType.IMAX] = 1.5m
    };

    private Dictionary<SeatType, decimal> GetValidSeatCoefficients() => new()
    {
        [SeatType.Regular] = 1.0m,
        [SeatType.VIP] = 1.25m,
        [SeatType.SweetBox] = 2.0m
    };

    [Fact]
    public void CreateForCinema_WithAllTypes_ShouldGenerateMatrixForEveryScreenAndSeatType()
    {
        // Arrange
        var screenCoeffs = GetValidScreenCoefficients();
        var seatCoeffs = GetValidSeatCoefficients();
        int expectedCount = Enum.GetValues<ScreenType>().Length * Enum.GetValues<SeatType>().Length;

        // Act
        var policies = PricingPolicy.CreateForCinema(
            _cinemaId,
            basePrice: 80_000m,
            weekendCoefficient: 1.2m,
            screenCoeffs,
            seatCoeffs);

        // Assert
        policies.Should().HaveCount(expectedCount);
        policies.Should().AllSatisfy(p =>
        {
            p.CinemaId.Should().Be(_cinemaId);
            p.BasePrice.Should().Be(80_000m);
            p.WeekendCoefficient.Should().Be(1.2m);
        });
    }

    [Fact]
    public void CreateForCinema_WhenScreenCoefficientMissing_ShouldThrowDomainException()
    {
        // Arrange
        var screenCoeffs = new Dictionary<ScreenType, decimal>
        {
            [ScreenType.TwoD] = 1.0m
            // ThreeD and IMAX missing
        };
        var seatCoeffs = GetValidSeatCoefficients();

        // Act
        var act = () => PricingPolicy.CreateForCinema(
            _cinemaId, 80_000m, 1.2m, screenCoeffs, seatCoeffs);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Screen coefficient for*is missing.*");
    }

    [Fact]
    public void CreateForCinema_WhenSeatCoefficientMissing_ShouldThrowDomainException()
    {
        // Arrange
        var screenCoeffs = GetValidScreenCoefficients();
        var seatCoeffs = new Dictionary<SeatType, decimal>
        {
            [SeatType.Regular] = 1.0m
            // VIP and SweetBox missing
        };

        // Act
        var act = () => PricingPolicy.CreateForCinema(
            _cinemaId, 80_000m, 1.2m, screenCoeffs, seatCoeffs);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Seat coefficient for*is missing.*");
    }

    [Theory]
    [InlineData(0, 1.2, 1.0, 1.0, "Base price must be positive.")]
    [InlineData(-500, 1.2, 1.0, 1.0, "Base price must be positive.")]
    [InlineData(80_000, 0, 1.0, 1.0, "Weekend coefficient must be positive.")]
    [InlineData(80_000, 1.2, 0, 1.0, "Screen coefficient must be positive.")]
    [InlineData(80_000, 1.2, 1.0, 0, "Seat coefficient must be positive.")]
    public void CreateForCinema_WhenCoefficientsInvalid_ShouldThrowDomainException(
        decimal basePrice, decimal weekend, decimal screenCoeff, decimal seatCoeff, string expectedError)
    {
        // Arrange
        var screenCoeffs = Enum.GetValues<ScreenType>().ToDictionary(s => s, _ => screenCoeff);
        var seatCoeffs = Enum.GetValues<SeatType>().ToDictionary(s => s, _ => seatCoeff);

        // Act
        var act = () => PricingPolicy.CreateForCinema(
            _cinemaId, basePrice, weekend, screenCoeffs, seatCoeffs);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage(expectedError);
    }

    [Theory]
    [InlineData(80_000, 1.0, 1.0, 1.2, false, 80_000)]   // TwoD + Regular weekday: 80k
    [InlineData(80_000, 1.0, 1.0, 1.2, true, 96_000)]    // TwoD + Regular weekend: 80k * 1.2 = 96k
    [InlineData(80_000, 1.5, 1.25, 1.2, false, 150_000)] // IMAX + VIP weekday: 80k * 1.5 * 1.25 = 150k
    [InlineData(80_000, 1.5, 1.25, 1.2, true, 180_000)]  // IMAX + VIP weekend: 80k * 1.5 * 1.25 * 1.2 = 180k
    [InlineData(75_450, 1.0, 1.0, 1.0, false, 75_000)]   // Rounding: 75450 -> 75000 (nearest 1000)
    [InlineData(75_500, 1.0, 1.0, 1.0, false, 76_000)]   // Rounding: 75500 -> 76000 (MidpointRounding.AwayFromZero)
    public void CalculatePrice_ShouldCalculateAndRoundToNearestThousand(
        decimal basePrice,
        decimal screenCoeff,
        decimal seatCoeff,
        decimal weekendCoeff,
        bool isWeekend,
        decimal expectedPrice)
    {
        // Arrange
        var screenCoeffs = Enum.GetValues<ScreenType>().ToDictionary(s => s, _ => screenCoeff);
        var seatCoeffs = Enum.GetValues<SeatType>().ToDictionary(s => s, _ => seatCoeff);

        var policy = PricingPolicy.CreateForCinema(
            _cinemaId, basePrice, weekendCoeff, screenCoeffs, seatCoeffs).First();

        // Act
        var price = policy.CalculatePrice(isWeekend);

        // Assert
        price.Should().Be(expectedPrice);
    }
}
