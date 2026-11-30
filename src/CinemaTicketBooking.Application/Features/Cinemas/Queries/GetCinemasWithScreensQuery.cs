using CinemaTicketBooking.Application.Features.Cinemas.Dtos;
using CinemaTicketBooking.Application.Features.Cinemas.Services;

namespace CinemaTicketBooking.Application.Features.Cinemas.Queries;

public class GetCinemasWithScreensQuery : IQuery<List<CinemaWithScreensDropdownDto>>
{
}

public class GetCinemasWithScreensQueryHandler(ICinemaQueryService service) : IQueryHandler<GetCinemasWithScreensQuery, List<CinemaWithScreensDropdownDto>>
{
    public async Task<List<CinemaWithScreensDropdownDto>> Handle(GetCinemasWithScreensQuery query, CancellationToken ct)
    {
        return await service.GetCinemasWithScreensDropdownAsync(ct);
    }
}