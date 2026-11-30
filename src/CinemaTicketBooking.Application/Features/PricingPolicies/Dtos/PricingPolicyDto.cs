namespace CinemaTicketBooking.Application.Features.PricingPolicies.Dtos;

public sealed record PricingPolicyDto(
    Guid Id,
    Guid CinemaId,
    decimal BasePrice,
    ScreenType ScreenType,
    SeatType SeatType,
    decimal ScreenCoefficient,
    decimal SeatCoefficient,
    decimal WeekendCoefficient,
    decimal WeekDayPrice,
    decimal WeekendPrice,
    DateTimeOffset CreatedAt
);
