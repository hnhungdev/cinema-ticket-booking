using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Cinemas.Dtos;
using CinemaTicketBooking.Application.Features.Cinemas.Services;

namespace CinemaTicketBooking.Application.Features.Cinemas.Queries;

public sealed record GetPagedCinemasQuery(
    int PageNumber,
    int PageSize,
    string? SearchTerm
) : IQuery<PagedResult<CinemaDto>>;
   

public class GetPagedCinemasValidator : AbstractValidator<GetPagedCinemasQuery>
{
    public GetPagedCinemasValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");
    }
}

public class GetPagedCinemasHandler(ICinemaQueryService service) : IQueryHandler<GetPagedCinemasQuery, PagedResult<CinemaDto>>
{
    public async Task<PagedResult<CinemaDto>> Handle(GetPagedCinemasQuery query, CancellationToken ct)
    {
        return await service.GetPagedCinemasAsync(query.PageNumber, query.PageSize, query.SearchTerm, ct);
    }
}

