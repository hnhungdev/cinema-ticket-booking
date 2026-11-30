namespace CinemaTicketBooking.Application.Features.Payments.Dtos;

public sealed record PaymentResultDto
{
    public Guid BookingId { get; init; }

    public Guid PaymentTransactionId { get; init; }

    public BookingStatus BookingStatus { get; init; }

    public PaymentAttemptStatus PaymentStatus { get; init; }

    public bool CanRetry { get; init; }

    public string MovieName { get; init; } = string.Empty;

    public string CinemaName { get; init; } = string.Empty;

    public DateOnly ShowDate { get; init; }

    public DateTimeOffset StartTime { get; init; }

    public string ScreenCode { get; init; } = string.Empty;

    public IReadOnlyList<string> Seats { get; init; } = [];

    public decimal TotalPrice { get; init; }

    public string? CheckInCode { get; init; } 
}