using CinemaTicketBooking.Application.Features.Movies.Dtos;
using CinemaTicketBooking.Application.Features.Movies.Services;

namespace CinemaTicketBooking.Application.Features.Movies.Queries;

public class GetUpcomingAndNowShowingMoviesQuery : IQuery<IReadOnlyList<MovieDto>>;

public class GetUpcomingAndNowShowingMoviesHandler(IMovieQueryService movieQueryService)
    : IQueryHandler<GetUpcomingAndNowShowingMoviesQuery, IReadOnlyList<MovieDto>>
{
    public async Task<IReadOnlyList<MovieDto>> Handle(GetUpcomingAndNowShowingMoviesQuery query, CancellationToken ct)
    {
        return await movieQueryService.GetUpcomingAndNowShowingMoviesAsync(ct);
    }
}
