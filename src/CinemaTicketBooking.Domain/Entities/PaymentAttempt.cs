namespace CinemaTicketBooking.Domain.Entities;

public class PaymentAttempt : AuditableEntity
{
    public Guid BookingId { get; private set; }

    public PaymentMethod Method { get; private set; }

    public string? GatewayTransactionId { get; private set; }

    public string? PaymentUrl { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentAttemptStatus Status { get; private set; }

    public string? FailureReason { get; private set; }

    public DateTimeOffset? PaidAt { get; private set; }

    public static PaymentAttempt Create(
        Guid bookingId,
        PaymentMethod method,
        decimal amount)
    {
        if (bookingId == Guid.Empty)
            throw new DomainException("Booking ID is required.");

        if (!Enum.IsDefined(method))
            throw new DomainException("Payment method is invalid.");

        if (amount <= 0)
            throw new DomainException("Payment amount must be positive.");

        var transaction = new PaymentAttempt
        {
            BookingId = bookingId,
            Amount = amount,
            Method = method,
            Status = PaymentAttemptStatus.Pending
        };
        return transaction;
    }

    public void InitializeGateway(
        string gatewayTransactionId,
        string paymentUrl)
    {
        if (string.IsNullOrWhiteSpace(gatewayTransactionId))
            throw new DomainException("Gateway transaction ID is required.");

        if (string.IsNullOrWhiteSpace(paymentUrl))
            throw new DomainException("Payment URL is required.");

        if (!string.IsNullOrEmpty(GatewayTransactionId))
            throw new DomainException("Gateway has already been initialized.");

        GatewayTransactionId = gatewayTransactionId;
        PaymentUrl = paymentUrl;
        Status = PaymentAttemptStatus.Pending;
    }

    public void MarkSuccess()
    {
        if (Status == PaymentAttemptStatus.Success)
            return;

        if (Status != PaymentAttemptStatus.Pending)
            throw new DomainException("Only pending transaction can be marked as success.");

        Status = PaymentAttemptStatus.Success;
        PaidAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string? failureReason = null)
    {
        if (Status == PaymentAttemptStatus.Failed)
            return;

        if (Status != PaymentAttemptStatus.Pending)
            throw new DomainException("Only pending transaction can be marked as failed.");

        Status = PaymentAttemptStatus.Failed;
        FailureReason = failureReason;
    }

    public void MarkCancelled()
    {
        if (Status != PaymentAttemptStatus.Pending)
            throw new DomainException("Only pending transaction can be marked as cancelled.");

        Status = PaymentAttemptStatus.Cancelled;
    }

    public void MarkExpired()
    {
        if (Status != PaymentAttemptStatus.Pending)
            return;

        Status = PaymentAttemptStatus.Expired;
    }
}
