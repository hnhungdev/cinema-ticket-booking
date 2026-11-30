namespace CinemaTicketBooking.Domain.Entities;

public class PricingPolicy : AggregateRoot
{
    public Guid CinemaId { get; private set; }

    public ScreenType ScreenType { get; private set; }

    public SeatType SeatType { get; private set; }

    public decimal BasePrice { get; private set; }

    public decimal ScreenCoefficient { get; private set; } = 1.0m;

    public decimal SeatCoefficient { get; private set; } = 1.0m;

    public decimal WeekendCoefficient { get; private set; } = 1.0m;

    public static IReadOnlyCollection<PricingPolicy> CreateForCinema(
        Guid cinemaId,
        decimal basePrice,
        decimal weekendCoefficient,
        IReadOnlyDictionary<ScreenType, decimal> screenCoefficients,
        IReadOnlyDictionary<SeatType, decimal> seatCoefficients)
    {
        if (cinemaId == Guid.Empty)
            throw new DomainException("Cinema ID is required.");

        var policies = new List<PricingPolicy>();

        foreach (var screenType in Enum.GetValues<ScreenType>())
        {
            if (!screenCoefficients.TryGetValue(screenType, out var screenCoefficient))
                throw new DomainException(
                    $"Screen coefficient for '{screenType}' is missing.");

            foreach (var seatType in Enum.GetValues<SeatType>())
            {
                if (!seatCoefficients.TryGetValue(seatType, out var seatCoefficient))
                    throw new DomainException(
                        $"Seat coefficient for '{seatType}' is missing.");

                ValidatePricingPolicy(basePrice, screenCoefficient, seatCoefficient, weekendCoefficient);

                policies.Add(new PricingPolicy
                {
                    CinemaId = cinemaId,
                    ScreenType = screenType,
                    SeatType = seatType,
                    BasePrice = basePrice,
                    ScreenCoefficient = screenCoefficient,
                    SeatCoefficient = seatCoefficient,
                    WeekendCoefficient = weekendCoefficient,
                });
            }
        }

        return policies;
    }

    public decimal CalculatePrice(bool isWeekend = false)
    {
        var price = BasePrice
            * ScreenCoefficient
            * SeatCoefficient
            * (isWeekend ? WeekendCoefficient : 1m);

        return Math.Round(price / 1000m, MidpointRounding.AwayFromZero) * 1000m;
    }

    private static void ValidatePricingPolicy(
        decimal basePrice, 
        decimal screenCoefficient, 
        decimal seatCoefficient, 
        decimal weekendCoefficient)
    {
        if (basePrice <= 0)
            throw new DomainException("Base price must be positive.");

        if (screenCoefficient <= 0)
            throw new DomainException("Screen coefficient must be positive.");

        if (seatCoefficient <= 0)
            throw new DomainException("Seat coefficient must be positive.");

        if (weekendCoefficient <= 0)
            throw new DomainException("Weekend coefficient must be positive.");
    }
}
