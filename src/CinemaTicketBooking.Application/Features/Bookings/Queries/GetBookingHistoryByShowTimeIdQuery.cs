using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Bookings.Services;

namespace CinemaTicketBooking.Application.Features.Bookings.Queries;

public sealed record GetBookingHistoryByShowTimeIdQuery(Guid ShowTimeId) : IQuery<IReadOnlyList<ShowTimeBookingDto>>;

public class GetBookingHistoryByShowTimeIdHandler(IBookingQueryService service) 
    : IQueryHandler<GetBookingHistoryByShowTimeIdQuery, IReadOnlyList<ShowTimeBookingDto>>
{
    public async Task<IReadOnlyList<ShowTimeBookingDto>> Handle(GetBookingHistoryByShowTimeIdQuery query, CancellationToken ct)
    {
        return await service.GetBookingHistoryByShowTimeIdAsync(query.ShowTimeId, ct);
    }
}
