namespace CinemaTicketBooking.Application.Features.Identity.Dtos;

public sealed record VerifyResetPasswordOtpRequest(
    string Email,
    string Otp,
    string NewPassword
);