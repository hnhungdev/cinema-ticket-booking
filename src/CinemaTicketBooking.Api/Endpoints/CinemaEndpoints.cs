using CinemaTicketBooking.Application.Features.Cinemas.Commands;
using CinemaTicketBooking.Application.Features.Cinemas.Dtos;
using CinemaTicketBooking.Application.Features.Cinemas.Queries;

namespace CinemaTicketBooking.Api.Endpoints;

public class CinemaEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminReadGroup = app.MapGroup("api/admin/cinemas")
            .WithTags("Admin Cinemas")
            .RequireAuthorization(PermissionNames.CinemasView);

        var adminManageGroup = app.MapGroup("api/admin/cinemas")
            .WithTags("Admin Cinemas")
            .RequireAuthorization(PermissionNames.CinemasManage);
            
        adminReadGroup.MapGet("/", GetPagedCinemasAsync);

        adminManageGroup.MapPost("/", CreateCinemaAsync);

        adminManageGroup.MapPut("/{id:guid}", UpdateCinemaAsync);

        adminManageGroup.MapPatch("/{id:guid}/activate", ActivateCinemaAsync);

        adminManageGroup.MapPatch("/{id:guid}/deactivate", DeactivateCinemaAsync);

        var group = app.MapGroup("api/cinemas")
            .WithTags("Cinemas");

        group.MapGet("/", GetCinemasAsync)
            .AllowAnonymous();
    }

    private static async Task<IResult> GetPagedCinemasAsync(
        ISender sender,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        [FromQuery] string? searchTerm,
        CancellationToken ct)
    {
        var query = new GetPagedCinemasQuery(pageNumber, pageSize, searchTerm);

        var result = await sender.Send(query, ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> CreateCinemaAsync(
        ISender sender,
        [FromBody] CreateCinemaDto cinema,
        CancellationToken ct)
    {
        var id = await sender.Send(new CreateCinemaCommand(cinema), ct);

        return Results.Created($"/api/admin/cinemas/{id}", id);
    }

    private static async Task<IResult> UpdateCinemaAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromBody] UpdateCinemaDto cinema,
        CancellationToken ct)
    {
        await sender.Send(new UpdateCinemaCommand(id, cinema), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> ActivateCinemaAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new ActivateCinemaCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> DeactivateCinemaAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new DeactivateCinemaCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> GetCinemasAsync(
        ISender sender,
        CancellationToken ct)
    {
        var cinemas = await sender.Send(new GetCinemasQuery(), ct);

        return Results.Ok(cinemas);
    }
}