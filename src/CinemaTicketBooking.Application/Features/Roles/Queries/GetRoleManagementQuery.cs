using CinemaTicketBooking.Application.Abstractions.Identity;

public class GetRoleManagementQuery : IQuery<RoleManagementDto>;

public class GetRoleManagementQueryHandler(IRoleService roleService) : IQueryHandler<GetRoleManagementQuery, RoleManagementDto>
{
    public async Task<RoleManagementDto> Handle(GetRoleManagementQuery query, CancellationToken ct)
    {
        return await roleService.GetRoleManagementAsync(ct);
    }
}