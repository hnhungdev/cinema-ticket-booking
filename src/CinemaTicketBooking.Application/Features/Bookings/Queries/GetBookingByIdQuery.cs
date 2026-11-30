using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Bookings.Services;

namespace CinemaTicketBooking.Application.Features.Bookings.Queries;

public sealed record GetBookingByIdQuery(Guid BookingId, Guid CustomerId) : IQuery<BookingDetailsDto>;

public class GetBookingByIdHandler(IBookingQueryService bookingQueryService) : IQueryHandler<GetBookingByIdQuery, BookingDetailsDto>
{

    public async Task<BookingDetailsDto> Handle(GetBookingByIdQuery query, CancellationToken ct)
    {
        var booking = await bookingQueryService.GetBookingByIdAsync(query.BookingId, query.CustomerId, ct);
        if (booking is null)
            throw new NotFoundException($"Booking with ID '{query.BookingId}' not found.");
            
        return booking;
    }
}

public class GetBookingByIdQueryValidator : AbstractValidator<GetBookingByIdQuery>
{
    public GetBookingByIdQueryValidator()
    {
        RuleFor(x => x.BookingId)
            .NotEmpty()
            .WithMessage("Booking ID is required.");

        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithMessage("Customer ID is required.");
    }
}
