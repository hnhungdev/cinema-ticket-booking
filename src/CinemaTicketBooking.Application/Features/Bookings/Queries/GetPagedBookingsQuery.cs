using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Bookings.Services;

namespace CinemaTicketBooking.Application.Features.Bookings.Queries;

public sealed record GetPagedBookingsQuery(
    int PageNumber,
    int PageSize,
    string? SearchTerm,
    BookingStatus? Status,
    Guid? CinemaId,
    DateOnly? Date)
    : IQuery<PagedResult<AdminBookingDto>>;

public sealed class GetPagedBookingsValidator : AbstractValidator<GetPagedBookingsQuery>
{
    public GetPagedBookingsValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");
    }
}

public sealed class GetPagedBookingsHandler(IBookingQueryService service)
    : IQueryHandler<GetPagedBookingsQuery, PagedResult<AdminBookingDto>>
{
    public async Task<PagedResult<AdminBookingDto>> Handle(
        GetPagedBookingsQuery query,
        CancellationToken ct)
    {
        return await service.GetPagedBookingsAsync(
            query.PageNumber,
            query.PageSize,
            query.SearchTerm,
            query.Status,
            query.CinemaId,
            query.Date,
            ct);
    }
}
