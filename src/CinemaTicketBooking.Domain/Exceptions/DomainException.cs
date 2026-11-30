namespace CinemaTicketBooking.Domain.Exceptions;

public sealed class DomainException : Exception
{
    public object? Details { get; }

    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, object? details) : base(message)
    {
        Details = details;
    }
}