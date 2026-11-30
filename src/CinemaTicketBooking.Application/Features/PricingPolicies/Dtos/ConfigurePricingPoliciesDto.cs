namespace CinemaTicketBooking.Application.Features.PricingPolicies.Dtos;

public record ConfigurePricingPolicyDto(
    Guid CinemaId,
    decimal BasePrice,
    Dictionary<ScreenType, decimal> ScreenCoefficients,
    Dictionary<SeatType, decimal> SeatCoefficients,
    decimal WeekendCoefficient);