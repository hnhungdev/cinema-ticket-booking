using CinemaTicketBooking.Application.Features.Movies.Commands;
using CinemaTicketBooking.Application.Features.Movies.Dtos;
using CinemaTicketBooking.Application.Features.Movies.Queries;
using CinemaTicketBooking.Domain.Enums;

namespace CinemaTicketBooking.Api.Endpoints;

public class MovieEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminReadGroup = app.MapGroup("api/admin/movies")
            .WithTags("Admin Movies")
            .RequireAuthorization(PermissionNames.MoviesView);

        var adminManageGroup = app.MapGroup("api/admin/movies")
            .WithTags("Admin Movies")
            .RequireAuthorization(PermissionNames.MoviesManage);

        adminReadGroup.MapGet("/", GetPagedMoviesAsync);

        adminManageGroup.MapPost("/", CreateMovieAsync);

        adminManageGroup.MapPut("/{id:guid}", UpdateMovieAsync);

        adminManageGroup.MapPatch("/{id:guid}/release-period", UpdateReleasePeriodAsync);

        adminManageGroup.MapDelete("/{id:guid}", DeleteMovieAsync);

        var group = app.MapGroup("api/movies")
            .WithTags("Movies");

        group.MapGet("/", GetMoviesAsync)
            .AllowAnonymous();

        group.MapGet("/{id:guid}", GetMovieByIdAsync)
            .AllowAnonymous();

        group.MapGet("/upcoming-now-showing", GetUpcomingAndNowShowingMoviesAsync)
            .AllowAnonymous();
    }

    private static async Task<IResult> GetPagedMoviesAsync(
        ISender sender,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        [FromQuery] string? searchTerm,
        [FromQuery] MovieStatus? status,
        CancellationToken ct)
    {
        var query = new GetPagedMoviesQuery(pageNumber, pageSize, searchTerm, status);

        var result = await sender.Send(query, ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> CreateMovieAsync(
        ISender sender,
        [FromBody] CreateMovieDto movie,
        CancellationToken ct)
    {
        var id = await sender.Send(new CreateMovieCommand(movie), ct);

        return Results.Created($"/api/movies/{id}", new { id });
    }

    private static async Task<IResult> UpdateMovieAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromBody] UpdateMovieDto movie,
        CancellationToken ct)
    {
        await sender.Send(new UpdateMovieCommand(id, movie), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> UpdateReleasePeriodAsync(
        ISender sender,
        [FromRoute] Guid id,
        [FromBody] UpdateReleasePeriodDto releasePeriod,
        CancellationToken ct)
    {
        await sender.Send(new UpdateReleasePeriodCommand(id, releasePeriod), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> DeleteMovieAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new DeleteMovieCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> GetMoviesAsync(
        ISender sender,
        CancellationToken ct)
    {
        var movies = await sender.Send(new GetMoviesQuery(), ct);

        return Results.Ok(movies);
    }

    private static async Task<IResult> GetMovieByIdAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        var movie = await sender.Send(new GetMovieByIdQuery(id), ct);

        return Results.Ok(movie);
    }

    private static async Task<IResult> GetUpcomingAndNowShowingMoviesAsync(
        ISender sender,
        CancellationToken ct)
    {
        var movies = await sender.Send(new GetUpcomingAndNowShowingMoviesQuery(), ct);

        return Results.Ok(movies);
    }
}

