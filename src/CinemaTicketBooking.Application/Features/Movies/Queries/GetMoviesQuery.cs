using CinemaTicketBooking.Application.Features.Movies.Dtos;
using CinemaTicketBooking.Application.Features.Movies.Services;

namespace CinemaTicketBooking.Application.Features.Movies.Queries;

public class GetMoviesQuery : IQuery<IReadOnlyList<MovieDto>>;

public class GetMoviesQueryHandler(IMovieQueryService movieQueryService)
    : IQueryHandler<GetMoviesQuery, IReadOnlyList<MovieDto>>
{
    public async Task<IReadOnlyList<MovieDto>> Handle(GetMoviesQuery query, CancellationToken ct)
    {
        return await movieQueryService.GetMoviesAsync(ct);
    }
}
