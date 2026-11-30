namespace CinemaTicketBooking.Application.Features.Identity.Dtos;

public sealed record VerifyRegisterOtpRequest(
    string Email,
    string Otp,
    string Password
);