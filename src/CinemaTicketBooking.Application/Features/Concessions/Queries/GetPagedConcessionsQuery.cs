using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Concessions.Dtos;
using CinemaTicketBooking.Application.Features.Concessions.Services;


namespace CinemaTicketBooking.Application.Features.Concessions.Queries;

public sealed record GetPagedConcessionsQuery(
    int PageNumber,
    int PageSize,
    string? SearchTerm = null) 
    : IQuery<PagedResult<ConcessionDto>>;

public class GetPagedConcessionsValidator : AbstractValidator<GetPagedConcessionsQuery>
{
    public GetPagedConcessionsValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");
    }
}


public class GetPagedConcessionsHandler(IConcessionQueryService service) : IQueryHandler<GetPagedConcessionsQuery, PagedResult<ConcessionDto>>
{
    public async Task<PagedResult<ConcessionDto>> Handle(GetPagedConcessionsQuery query, CancellationToken ct)
    {
         return await service.GetPagedConcessionsAsync(query.PageNumber, query.PageSize, query.SearchTerm, ct);
    }
}