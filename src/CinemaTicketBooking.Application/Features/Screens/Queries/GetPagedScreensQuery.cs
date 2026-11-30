using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Screens.Dtos;
using CinemaTicketBooking.Application.Features.Screens.Services;

namespace CinemaTicketBooking.Application.Features.Screens.Queries;

public sealed record GetPagedScreensQuery(
    int PageNumber,
    int PageSize,
    Guid? CinemaId = null,
    string? SearchTerm = null)
    : IQuery<PagedResult<ScreenDto>>;

public class GetPagedScreensValidator : AbstractValidator<GetPagedScreensQuery>
{
    public GetPagedScreensValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");

       RuleFor(x => x.CinemaId)
            .NotEqual(Guid.Empty)
            .When(x => x.CinemaId.HasValue)
            .WithMessage("Cinema ID is invalid.");
    }
}

public class GetPagedScreensHandler(IScreenQueryService service) : IQueryHandler<GetPagedScreensQuery, PagedResult<ScreenDto>>
{
    public async Task<PagedResult<ScreenDto>> Handle(GetPagedScreensQuery query, CancellationToken ct)
    {
        return await service.GetPagedScreensAsync(query.PageNumber, query.PageSize, query.CinemaId, query.SearchTerm, ct);
    }
}

