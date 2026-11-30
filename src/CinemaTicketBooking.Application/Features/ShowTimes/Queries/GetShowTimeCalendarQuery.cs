using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;
using CinemaTicketBooking.Application.Features.ShowTimes.Services;

namespace CinemaTicketBooking.Application.Features.ShowTimes.Queries;

public record GetShowTimeCalendarQuery(GetShowTimeCalendarRequest Request) : IQuery<List<ShowTimeCalendarModel>>;

public class GetShowTimeCalendarQueryHandler(IShowTimeQueryService service) : IQueryHandler<GetShowTimeCalendarQuery, List<ShowTimeCalendarModel>>
{
    public async Task<List<ShowTimeCalendarModel>> Handle(GetShowTimeCalendarQuery query, CancellationToken ct)
    {
        var result = await service.GetShowTimeCalendarAsync(query.Request, ct);
        return result;
    }
}