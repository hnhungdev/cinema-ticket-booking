using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Features.Bookings.Queries;
using CinemaTicketBooking.Application.Features.Cinemas.Queries;
using CinemaTicketBooking.Application.Features.Movies.Queries;
using CinemaTicketBooking.Application.Features.ShowTimes.Commands;
using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;
using CinemaTicketBooking.Application.Features.ShowTimes.Queries;

namespace CinemaTicketBooking.Api.Endpoints;

public sealed class ShowTimeEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminReadGroup = app.MapGroup("api/admin/showtimes")
            .WithTags("Admin ShowTimes")
            .RequireAuthorization(PermissionNames.ShowTimesView);

        var adminManageGroup = app.MapGroup("api/admin/showtimes")
            .WithTags("Admin ShowTimes")
            .RequireAuthorization(PermissionNames.ShowTimesManage);

        adminReadGroup.MapGet("/calendar", GetShowTimeCalendarAsync);

        adminReadGroup.MapGet("/master-data", GetShowTimeMasterDataAsync);

        adminReadGroup.MapGet("/seat-selection-data/{id:guid}", GetSeatSelectionDataAsync);

        adminManageGroup.MapPost("/", CreateShowTimeAsync);

        adminManageGroup.MapDelete("/{id:guid}", DeleteShowTimeAsync);

        var group = app.MapGroup("api/showtimes")
            .WithTags("ShowTimes");

        group.MapGet("/", GetShowTimesAsync)
            .AllowAnonymous();

        group.MapGet("/{id:guid}", GetShowTimeByIdAsync)
            .AllowAnonymous();

        group.MapPost("/{id:guid}/seats/{seatId:guid}/lock", LockShowTimeSeatAsync)
            .RequireAuthorization()
            .RequireRateLimiting("sliding");

        group.MapPost("/{id:guid}/seats/{seatId:guid}/release", ReleaseShowTimeSeatAsync)
            .RequireAuthorization();

        group.MapPost("/{id:guid}/seats/lock", LockShowTimeSeatsAsync)
            .RequireAuthorization()
            .RequireRateLimiting("sliding");

        group.MapPost("/{id:guid}/seats/release", ReleaseShowTimeSeatsAsync)
            .RequireAuthorization();

        group.MapPost("/{id:guid}/seats/validate-selection", ValidateSeatSelectionAsync)
            .RequireAuthorization();

    }

    private static async Task<IResult> GetShowTimeCalendarAsync(
        ISender sender, 
        [AsParameters] GetShowTimeCalendarRequest request)
    {
        var result = await sender.Send(new GetShowTimeCalendarQuery(request));
        return Results.Ok(result);
    }

    private static async Task<IResult> GetShowTimeMasterDataAsync(
        ISender sender)
    {
        var movies = await sender.Send(new GetActiveMoviesQuery());
        var cinemas = await sender.Send(new GetCinemasWithScreensQuery());

        return Results.Ok(new
        {
            Movies = movies,
            Cinemas = cinemas
        });
    }

    private static async Task<IResult> GetSeatSelectionDataAsync(
        ISender sender, 
        [FromRoute] Guid id)
    {
        var showtime = await sender.Send(new GetShowTimeByIdQuery(id));
        var bookingHistory = await sender.Send(new GetBookingHistoryByShowTimeIdQuery(id));
        return Results.Ok(new { ShowTime = showtime, BookingHistory = bookingHistory });
    }

    private static async Task<IResult> CreateShowTimeAsync(
        ISender sender, 
        [FromBody] CreateShowTimeDto showTime)
    {
        var id = await sender.Send(new CreateShowTimeCommand(showTime));
        return Results.Created($"/api/admin/showtimes/{id}", new { Id = id });
    }

    private static async Task<IResult> DeleteShowTimeAsync(
        ISender sender, 
        [FromRoute] Guid id)
    {
        await sender.Send(new DeleteShowTimeCommand(id));
        return Results.NoContent();
    }

    private static async Task<IResult> GetShowTimesAsync(
        ISender sender, 
        [AsParameters] GetShowTimesRequest request)
    {
        var result = await sender.Send(new GetShowTimesQuery(request));
        return Results.Ok(result);
    }

    private static async Task<IResult> GetShowTimeByIdAsync(
        ISender sender, 
        [FromRoute] Guid id)
    {
        var result = await sender.Send(new GetShowTimeByIdQuery(id));
        return Results.Ok(result);
    }

    private static async Task<IResult> LockShowTimeSeatAsync(
        ISender sender, 
        ICurrentUser currentUser,
        [FromRoute] Guid id,
        [FromRoute] Guid seatId)
    {
        await sender.Send(new LockShowTimeSeatCommand(id, seatId, currentUser.UserId));
        return Results.NoContent();
    }

    private static async Task<IResult> ReleaseShowTimeSeatAsync(
        ISender sender, 
        ICurrentUser currentUser,
        [FromRoute] Guid id, 
        [FromRoute] Guid seatId)
    {
        await sender.Send(new ReleaseShowTimeSeatCommand(id, seatId, currentUser.UserId));
        return Results.NoContent();
    }

    private static async Task<IResult> LockShowTimeSeatsAsync(
        ISender sender, 
        ICurrentUser currentUser,
        [FromRoute] Guid id,
        [FromBody] List<Guid> seatIds,
        CancellationToken ct)
    {
        await sender.Send(new LockShowTimeSeatsCommand(id, seatIds, currentUser.UserId), ct);
        return Results.NoContent();
    }

    private static async Task<IResult> ReleaseShowTimeSeatsAsync(
        ISender sender, 
        ICurrentUser currentUser,
        [FromRoute] Guid id, 
        [FromBody] List<Guid> seatIds,
        CancellationToken ct)
    {
        await sender.Send(new ReleaseShowTimeSeatsCommand(id, seatIds, currentUser.UserId), ct);
        return Results.NoContent();
    }

    private static async Task<IResult> ValidateSeatSelectionAsync(
        ISender sender,
        ICurrentUser currentUser,
        [FromRoute] Guid id,
        [FromBody] List<Guid> seatIds,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new ValidateSeatSelectionQuery(id, seatIds, currentUser.UserId),
            ct);
        return Results.Ok(result);
    }
}