namespace CinemaTicketBooking.Application.Common.Exceptions;

public sealed class NoPermissionException : Exception
{
    public object? Details { get; }

    public NoPermissionException(string message, object? details = null) : base(message)
    {
        Details = details;
    }
}
