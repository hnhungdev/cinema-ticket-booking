using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Features.Users.Commands;
using CinemaTicketBooking.Application.Features.Users.Queries;

namespace CinemaTicketBooking.Api.Endpoints;

public class UserEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminReadGroup = app.MapGroup("api/admin/users")
            .WithTags("Admin - Users")
            .RequireAuthorization(PermissionNames.UserSystemView);

        var adminManageGroup = app.MapGroup("api/admin/users")
            .WithTags("Admin - Users")
            .RequireAuthorization(PermissionNames.UserSystemManage);

        adminReadGroup.MapGet("", GetPagedUsersAsync);

        adminManageGroup.MapPost("", CreateUserAsync);

        adminManageGroup.MapPut("{id:guid}", UpdateUserAsync);

        adminManageGroup.MapPatch("{id:guid}/reset-password", ResetPasswordAsync);

        adminManageGroup.MapPatch("{id:guid}/lock", LockUserAsync);

        adminManageGroup.MapPatch("{id:guid}/unlock", UnlockUserAsync);
    }

    private static async Task<IResult> GetPagedUsersAsync(
        ISender sender,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        [FromQuery] string? searchTerm,
        [FromQuery] string? role,
        [FromQuery] string? status,
        CancellationToken ct)
    {
        var query = new GetPagedUsersQuery(pageNumber, pageSize, searchTerm, role, status);

        var result = await sender.Send(query, ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> CreateUserAsync(
        ISender sender,
        [FromBody] CreateUserDto dto,
        CancellationToken ct)
    {
        await sender.Send(new CreateUserCommand(dto), ct);
        return Results.Ok();
    }

    private static async Task<IResult> UpdateUserAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromBody] UpdateUserDto dto,
        CancellationToken ct)
    {
        await sender.Send(new UpdateUserCommand(id, dto), ct);
        return Results.NoContent();
    }

    private static async Task<IResult> ResetPasswordAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromBody] ResetPasswordDto dto,
        CancellationToken ct)
    {
        await sender.Send(new ResetPasswordCommand(id, dto), ct);
        return Results.NoContent();
    }

    private static async Task<IResult> LockUserAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new LockUserCommand(id), ct);
        return Results.NoContent();
    }

    private static async Task<IResult> UnlockUserAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new UnlockUserCommand(id), ct);
        return Results.NoContent();
    }
}