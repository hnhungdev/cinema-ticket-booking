using CinemaTicketBooking.Application.Features.Cinemas.Dtos;
using CinemaTicketBooking.Application.Features.Cinemas.Services;

namespace CinemaTicketBooking.Application.Features.Cinemas.Queries;

public class GetCinemasQuery : IQuery<IReadOnlyList<CinemaDto>>;

public class GetCinemasQueryHandler(ICinemaQueryService service) : IQueryHandler<GetCinemasQuery, IReadOnlyList<CinemaDto>>
{
    public async Task<IReadOnlyList<CinemaDto>> Handle(GetCinemasQuery query, CancellationToken ct)
    {
        return await service.GetCinemasAsync(ct);
    }
}
