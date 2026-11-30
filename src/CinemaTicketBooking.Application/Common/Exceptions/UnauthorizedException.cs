namespace CinemaTicketBooking.Application.Common.Exceptions;

public sealed class UnauthorizedException : Exception
{
    public object? Details { get; }

    public UnauthorizedException(string message, object? details = null) : base(message)
    {
        Details = details;
    }
}