using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Common.Pagination;

namespace CinemaTicketBooking.Application.Features.Users.Queries;

public sealed record GetPagedUsersQuery(
    int PageNumber,
    int PageSize,
    string? SearchTerm = null,
    string? Role = null,
    string? Status = null)
    : IQuery<PagedResult<UserDto>>;


public class GetPagedUsersValidator : AbstractValidator<GetPagedUsersQuery>
{
    public GetPagedUsersValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.Status)
            .Must(status =>
                string.IsNullOrWhiteSpace(status) ||
                status.Equals("all", StringComparison.OrdinalIgnoreCase) ||
                status.Equals("active", StringComparison.OrdinalIgnoreCase) ||
                status.Equals("locked", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Status must be one of: all, active, or locked.");
    }
}

public class GetPagedUsersHandler(IUserService service) 
    : IQueryHandler<GetPagedUsersQuery, PagedResult<UserDto>>
{
    public async Task<PagedResult<UserDto>> Handle(GetPagedUsersQuery query, CancellationToken ct)
    {
        return await service.GetPagedUsersAsync(
            query.PageNumber,
            query.PageSize,
            query.SearchTerm,
            query.Role,
            query.Status,
            ct);
    }
}