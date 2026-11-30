using CinemaTicketBooking.Application.Features.Cinemas.Dtos;
using CinemaTicketBooking.Application.Features.Cinemas.Services;

namespace CinemaTicketBooking.Application.Features.Cinemas.Queries;

public class GetCinemaDropdownQuery : IQuery<IReadOnlyList<CinemaDropdownDto>>;

public class GetCinemaDropdownHandler(ICinemaQueryService service) : IQueryHandler<GetCinemaDropdownQuery, IReadOnlyList<CinemaDropdownDto>>
{
    public async Task<IReadOnlyList<CinemaDropdownDto>> Handle(GetCinemaDropdownQuery query, CancellationToken ct)
    {
        return await service.GetCinemaDropdownAsync(ct);
    }
}
