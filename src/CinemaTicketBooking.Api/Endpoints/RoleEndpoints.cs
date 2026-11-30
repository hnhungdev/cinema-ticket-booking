using CinemaTicketBooking.Application.Features.Roles.Commands;
using CinemaTicketBooking.Application.Features.Roles.Dtos;
using CinemaTicketBooking.Application.Features.Roles.Queries;

public class RoleEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var readGroup = app.MapGroup("/api/admin/roles")
            .WithTags("Admin - Roles")
            .RequireAuthorization(PermissionNames.UserSystemView);

        var manageGroup = app.MapGroup("/api/admin/roles")
            .WithTags("Admin - Roles")
            .RequireAuthorization(PermissionNames.UserSystemManage);

        readGroup.MapGet("/dropdown", GetAllRolesAsync);
        readGroup.MapGet("/", GetRoleManagementAsync);

        manageGroup.MapPut("/{roleId:guid}/permissions", UpdateRolePermissionsAsync);
    }

    private static async Task<IResult> GetAllRolesAsync(
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetAllRolesQuery(), ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetRoleManagementAsync(
        ISender sender,
        CancellationToken ct)
    {
        var query = new GetRoleManagementQuery();
        var result = await sender.Send(query, ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> UpdateRolePermissionsAsync(
        ISender sender,
        Guid roleId,
        [FromBody] UpdateRolePermissionsDto dto,
        CancellationToken ct)
    {
        var command = new UpdateRolePermissionsCommand(roleId, dto);
        await sender.Send(command, ct);
        return Results.NoContent();
    }
}