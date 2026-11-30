using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;

namespace CinemaTicketBooking.Application.Features.Bookings.Services;

public interface IBookingQueryService
{
    Task<IReadOnlyList<ShowTimeBookingDto>> GetBookingHistoryByShowTimeIdAsync(
        Guid showTimeId,
        CancellationToken ct = default);

    Task<PagedResult<BookingSummaryDto>> GetBookingHistoryByCustomerIdAsync(
        int pageNumber,
        int pageSize,
        Guid customerId,
        DateOnly? date,
        CancellationToken ct = default);

    Task<PagedResult<AdminBookingDto>> GetPagedBookingsAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        BookingStatus? status,
        Guid? cinemaId,
        DateOnly? date,
        CancellationToken ct = default);

    Task<AdminBookingDto?> GetAdminBookingByIdAsync(
        Guid bookingId,
        CancellationToken ct = default);

    Task<BookingDetailsDto?> GetBookingByIdAsync(
        Guid bookingId,
        Guid customerId,
        CancellationToken ct = default);
}