using CinemaTicketBooking.Application.Features.Concessions.Commands;
using CinemaTicketBooking.Application.Features.Concessions.Dtos;
using CinemaTicketBooking.Application.Features.Concessions.Queries;

namespace CinemaTicketBooking.Api.Endpoints;

public class ConcessionEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminReadGroup = app.MapGroup("api/admin/concessions")
            .WithTags("Admin Concessions")
            .RequireAuthorization(PermissionNames.ConcessionsView);

        var adminManageGroup = app.MapGroup("api/admin/concessions")
            .WithTags("Admin Concessions")
            .RequireAuthorization(PermissionNames.ConcessionsManage);

        adminReadGroup.MapGet("/", GetPagedConcessionsAsync);

        adminManageGroup.MapPost("/", CreateConcessionAsync);

        adminManageGroup.MapPut("/{id:guid}", UpdateConcessionAsync);

        adminManageGroup.MapPatch("/{id:guid}/activate", ActivateConcessionAsync);

        adminManageGroup.MapPatch("/{id:guid}/deactivate", DeactivateConcessionAsync);

        adminManageGroup.MapDelete("/{id:guid}", DeleteConcessionAsync);
        
        var group = app.MapGroup("api/concessions")
            .WithTags("Concessions");

        group.MapGet("/", GetConcessionsAsync)
            .AllowAnonymous();
    }

    private static async Task<IResult> GetPagedConcessionsAsync(
        ISender sender,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        [FromQuery] string? searchTerm,
        CancellationToken ct)
    {
        var query = new GetPagedConcessionsQuery(pageNumber, pageSize, searchTerm);

        var result = await sender.Send(query, ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> CreateConcessionAsync(
        ISender sender,
        [FromBody] CreateConcessionDto concession,
        CancellationToken ct)
    {
        var id = await sender.Send(new CreateConcessionCommand(concession), ct);

        return Results.Created($"/api/admin/concessions/{id}", new { Id = id });
    }

    private static async Task<IResult> UpdateConcessionAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromBody] UpdateConcessionDto concession,
        CancellationToken ct)
    {
        await sender.Send(new UpdateConcessionCommand(id, concession), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> ActivateConcessionAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new ActivateConcessionCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> DeactivateConcessionAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new DeactivateConcessionCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> DeleteConcessionAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new DeleteConcessionCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> GetConcessionsAsync(
        ISender sender,
        CancellationToken ct)
    {
        var concessions = await sender.Send(new GetConcessionsQuery(), ct);

        return Results.Ok(concessions);
    }
}