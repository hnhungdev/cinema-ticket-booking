using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Movies.Dtos;
using CinemaTicketBooking.Application.Features.Movies.Services;

namespace CinemaTicketBooking.Application.Features.Movies.Queries;

public sealed record GetPagedMoviesQuery(
    int PageNumber,
    int PageSize,
    string? SearchTerm = null,
    MovieStatus? Status = null)
    : IQuery<PagedResult<MovieDto>>;

public class GetPagedMoviesValidator : AbstractValidator<GetPagedMoviesQuery>
{
    public GetPagedMoviesValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Page number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");
    }
}


public class GetPagedMoviesHandler(IMovieQueryService service) : IQueryHandler<GetPagedMoviesQuery, PagedResult<MovieDto>>
{
    public async Task<PagedResult<MovieDto>> Handle(GetPagedMoviesQuery query, CancellationToken ct)
    {
        return await service.GetPagedMoviesAsync(query.PageNumber, query.PageSize, query.SearchTerm, query.Status, ct);
    }
}
