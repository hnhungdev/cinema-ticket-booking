using CinemaTicketBooking.Application.Features.Screens.Commands;
using CinemaTicketBooking.Application.Features.Screens.Dtos;
using CinemaTicketBooking.Application.Features.Screens.Queries;

namespace CinemaTicketBooking.Api.Endpoints;

public class ScreenEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminReadGroup = app.MapGroup("api/admin/screens")
            .WithTags("Screens")
            .RequireAuthorization(PermissionNames.ScreensView);

        var adminManageGroup = app.MapGroup("api/admin/screens")
            .WithTags("Screens")
            .RequireAuthorization(PermissionNames.ScreensManage);

        adminReadGroup.MapGet("/", GetPagedScreensAsync);

        adminReadGroup.MapGet("/{id:guid}", GetScreenByIdAsync);

        adminManageGroup.MapPost("/", CreateScreenAsync);

        adminManageGroup.MapPut("/{id:guid}", UpdateScreenAsync);

        adminManageGroup.MapPatch("/{id:guid}/activate", ActivateScreenAsync);

        adminManageGroup.MapPatch("/{id:guid}/deactivate", DeactivateScreenAsync);

        adminManageGroup.MapPatch("/{id:guid}/seats/{seatId:guid}/activate", ActivateSeatAsync);

        adminManageGroup.MapPatch("/{id:guid}/seats/{seatId:guid}/deactivate", DeactivateSeatAsync);
    }

    private static async Task<IResult> GetPagedScreensAsync(
        ISender sender,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        [FromQuery] Guid? cinemaId,
        [FromQuery] string? searchTerm,
        CancellationToken ct)
    {
        var query = new GetPagedScreensQuery(pageNumber, pageSize, cinemaId, searchTerm);

        var result = await sender.Send(query, ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> GetScreenByIdAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        var query = new GetScreenByIdQuery(id);

        var result = await sender.Send(query, ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> CreateScreenAsync(
        ISender sender,
        [FromBody] CreateScreenDto screen,
        CancellationToken ct)
    {
        var id = await sender.Send(new CreateScreenCommand(screen), ct);

        return Results.Created($"/api/admin/screens/{id}", id);
    }

    private static async Task<IResult> UpdateScreenAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromBody] UpdateScreenDto screen,
        CancellationToken ct)
    {
        await sender.Send(new UpdateScreenCommand(id, screen), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> ActivateScreenAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new ActivateScreenCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> DeactivateScreenAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new DeactivateScreenCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> ActivateSeatAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromRoute] Guid seatId,
        CancellationToken ct)
    {
        await sender.Send(new ActivateScreenSeatCommand(id, seatId), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> DeactivateSeatAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromRoute] Guid seatId,
        CancellationToken ct)
    {
        await sender.Send(new DeactivateScreenSeatCommand(id, seatId), ct);

        return Results.NoContent();
    }
}