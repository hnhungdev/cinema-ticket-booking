using CinemaTicketBooking.Application.Features.Movies.Dtos;
using CinemaTicketBooking.Application.Features.Movies.Services;

namespace CinemaTicketBooking.Application.Features.Movies.Queries;

public sealed record GetMovieByIdQuery(Guid Id) : IQuery<MovieDto>;

public class GetMovieByIdQueryValidator : AbstractValidator<GetMovieByIdQuery>
{
    public GetMovieByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Movie ID is required.");
    }
}

public class GetMovieByIdQueryHandler(IMovieQueryService service)
    : IQueryHandler<GetMovieByIdQuery, MovieDto>
{
    public async Task<MovieDto> Handle(GetMovieByIdQuery query, CancellationToken ct)
    {
        return await service.GetMovieByIdAsync(query.Id, ct)
            ?? throw new NotFoundException($"Movie with ID '{query.Id}' not found.");
    }
}