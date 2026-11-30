using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Bookings.Services;

namespace CinemaTicketBooking.Application.Features.Bookings.Queries;

public sealed record GetBookingHistoryByCustomerIdQuery(
    int PageNumber,
    int PageSize,
    Guid CustomerId,
    DateOnly? Date)
    : IQuery<PagedResult<BookingSummaryDto>>;

public sealed class GetBookingHistoryByCustomerIdValidator
    : AbstractValidator<GetBookingHistoryByCustomerIdQuery>
{
    public GetBookingHistoryByCustomerIdValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithMessage("Customer ID is required.");
    }
}

public class GetBookingHistoryByCustomerIdHandler(IBookingQueryService bookingQueryService) 
    : IQueryHandler<GetBookingHistoryByCustomerIdQuery, PagedResult<BookingSummaryDto>>
{
    public async Task<PagedResult<BookingSummaryDto>> Handle(GetBookingHistoryByCustomerIdQuery query, CancellationToken ct)
    {
        return await bookingQueryService.GetBookingHistoryByCustomerIdAsync(
            query.PageNumber,
            query.PageSize,
            query.CustomerId,
            query.Date,
            ct);
    }
}