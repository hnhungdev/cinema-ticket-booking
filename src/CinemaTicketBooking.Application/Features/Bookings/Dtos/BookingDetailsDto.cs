namespace CinemaTicketBooking.Application.Features.Bookings.Dtos;

public record BookingDetailsDto : BookingSummaryDto
{
    public string? CheckinQrCode { get; set; }

    public DateTimeOffset? PaymentExpiresAt { get; set; }

    public bool CanRetryPayment { get; set; }

    public PaymentAttemptStatus PaymentStatus { get; set; }

    public string PaymentUrl { get; set; } = string.Empty;

    public string GatewayTransactionId { get; set; } = string.Empty;

    public List<BookingTicketDto> Tickets { get; set; } = [];
    
    public List<BookingConcessionDto> Concessions { get; set; } = [];
}


public record BookingTicketDto(string SeatCode, decimal Price);

public record BookingConcessionDto(
    string Name,
    decimal Price,
    int Quantity,
    decimal Amount);

