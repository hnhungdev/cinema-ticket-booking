using CinemaTicketBooking.Application.Features.Movies.Dtos;
using CinemaTicketBooking.Application.Features.Movies.Services;

namespace CinemaTicketBooking.Application.Features.Movies.Queries;

public class GetActiveMoviesQuery : IQuery<List<MovieDropdownDto>>;

public class GetActiveMoviesQueryHandler(IMovieQueryService service) : IQueryHandler<GetActiveMoviesQuery, List<MovieDropdownDto>>
{
    public async Task<List<MovieDropdownDto>> Handle(GetActiveMoviesQuery query, CancellationToken ct)
    {
        return await service.GetActiveMoviesAsync(ct);
    }
}