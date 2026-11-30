using CinemaTicketBooking.Application.Abstractions.Otp;

namespace CinemaTicketBooking.Application.Features.Identity.EventHandlers;

public sealed record OtpGeneratedEvent(
    string Email,
    string Otp,
    OtpTypeEnum OtpType) : INotification;