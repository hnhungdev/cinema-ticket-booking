using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Features.Bookings.Command;
using CinemaTicketBooking.Application.Features.Bookings.Commands;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Bookings.Queries;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Domain.Enums;

namespace CinemaTicketBooking.Api.Endpoints;

public class BookingEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminGroup = app.MapGroup("api/admin/bookings")
            .WithTags("Admin Bookings");

        adminGroup.MapGet("/", GetPagedBookingsAsync)
            .RequireAuthorization(PermissionNames.BookingsView);

        adminGroup.MapPost("/check-in", CheckInBookingAsync)
            .RequireAuthorization(PermissionNames.BookingsManage);

        adminGroup.MapPut("/{id:guid}/cancel", AdminCancelBookingAsync)
            .RequireAuthorization(PermissionNames.BookingsManage);

        var group = app.MapGroup("api/bookings")
            .WithTags("Bookings")
            .RequireAuthorization();

        group.MapPost("/", CreateBookingAsync);

        group.MapPut("/{id:guid}/cancel", CancelBookingAsync);

        group.MapGet("/history", GetMyBookingsAsync);

        group.MapGet("/{id:guid}", GetBookingById);

        group.MapPost("/{id:guid}/retry-payment", RetryPayment);
    }

    private static async Task<IResult> GetPagedBookingsAsync(
        ISender sender,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        [FromQuery] string? searchTerm,
        [FromQuery] BookingStatus? status,
        [FromQuery] Guid? cinemaId,
        [FromQuery] DateOnly? date,
        CancellationToken ct)
    {
        var query = new GetPagedBookingsQuery(
            pageNumber,
            pageSize,
            searchTerm,
            status,
            cinemaId,
            date);
        var result = await sender.Send(query, ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> CheckInBookingAsync(
        ISender sender,
        [FromBody] CheckInBookingDto dto,
        CancellationToken ct)
    {
        await sender.Send(new CheckInBookingCommand(dto.Code), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> AdminCancelBookingAsync(
        ISender sender,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new AdminCancelBookingCommand(id), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> CreateBookingAsync(
        ISender sender,
        ICurrentUser currentUser,
        [FromBody] CreateBookingDto dto,
        CancellationToken ct)
    {
        var bookingId = await sender.Send(new CreateBookingCommand(currentUser.UserId, dto), ct);

        return Results.Created($"/api/bookings/{bookingId}", bookingId);
    }

    private static async Task<IResult> CancelBookingAsync(
        ISender sender,
        ICurrentUser currentUser,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        await sender.Send(new CancelBookingCommand(id, currentUser.UserId), ct);

        return Results.NoContent();
    }

    private static async Task<IResult> GetMyBookingsAsync(
        ISender sender,
        ICurrentUser currentUser,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        [FromQuery] DateOnly? date,
        CancellationToken ct)
    {
        var query = new GetBookingHistoryByCustomerIdQuery(pageNumber, pageSize, currentUser.UserId, date);

        var result = await sender.Send(query, ct);

        return Results.Ok(result);
    }

    private static async Task<IResult> GetBookingById(
        ISender sender,
        ICurrentUser currentUser,
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetBookingByIdQuery(id, currentUser.UserId), ct);
        
        return Results.Ok(result);
    }

    private static async Task<IResult> RetryPayment(
        ISender sender,
        ICurrentUser currentUser,
        Guid id,
        [FromBody] RetryPaymentDto dto,
        CancellationToken ct)
    {
        var response = await sender.Send(new RetryPaymentCommand(currentUser.UserId, id, dto), ct);

        return Results.Ok(response);
    }
}