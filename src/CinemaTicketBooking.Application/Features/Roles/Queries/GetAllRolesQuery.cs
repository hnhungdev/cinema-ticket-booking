using CinemaTicketBooking.Application.Abstractions.Identity;

namespace CinemaTicketBooking.Application.Features.Roles.Queries;

public sealed record GetAllRolesQuery : IQuery<IReadOnlyList<RoleDropdownDto>>;

public sealed class GetAllRolesQueryHandler(IRoleService roleService)
    : IQueryHandler<GetAllRolesQuery, IReadOnlyList<RoleDropdownDto>>
{
    public Task<IReadOnlyList<RoleDropdownDto>> Handle(
        GetAllRolesQuery query,
        CancellationToken ct)
    {
        return roleService.GetAllRolesAsync(ct);
    }
}
