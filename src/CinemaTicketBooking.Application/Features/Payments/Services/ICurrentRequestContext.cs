namespace CinemaTicketBooking.Application.Features.Payments.Services;

public interface ICurrentRequestContext
{
    string IpAddress { get; }
}