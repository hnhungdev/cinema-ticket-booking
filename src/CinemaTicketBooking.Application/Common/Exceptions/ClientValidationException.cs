namespace CinemaTicketBooking.Application.Common.Exceptions;

public sealed class ClientValidationException : Exception
{
    public object? Details { get; }

    public ClientValidationException(string message, object? details = null) : base(message)
    {
        Details = details;
    }
}