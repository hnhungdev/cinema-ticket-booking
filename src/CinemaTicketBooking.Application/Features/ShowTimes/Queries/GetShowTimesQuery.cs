using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;
using CinemaTicketBooking.Application.Features.ShowTimes.Services;

namespace CinemaTicketBooking.Application.Features.ShowTimes.Queries;

public sealed record GetShowTimesQuery(GetShowTimesRequest Request) : IQuery<IReadOnlyList<ShowTimeDto>>;

public class GetShowTimesQueryHandler(IShowTimeQueryService service)
    : IQueryHandler<GetShowTimesQuery, IReadOnlyList<ShowTimeDto>>
{
    public async Task<IReadOnlyList<ShowTimeDto>> Handle(GetShowTimesQuery query, CancellationToken ct)
    {
        return await service.GetShowTimesAsync(
            query.Request.CinemaId,
            query.Request.MovieId,
            query.Request.ScreenId,
            query.Request.Date,
            ct);
    }
}
