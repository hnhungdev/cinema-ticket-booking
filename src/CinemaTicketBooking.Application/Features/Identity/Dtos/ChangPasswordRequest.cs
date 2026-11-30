namespace CinemaTicketBooking.Application.Features.Identity.Dtos;

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);