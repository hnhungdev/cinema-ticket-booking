using System.Globalization;
using System.Security.Cryptography;

namespace CinemaTicketBooking.Domain.Entities;

public class Booking : AggregateRoot
{
    public Guid UserId { get; private set; }

    public string UserFullName { get; private set; } = string.Empty;

    public string UserEmail { get; private set; } = string.Empty;

    public Guid MovieId { get; private set; }

    public string MovieName { get; private set; } = string.Empty;

    public Guid CinemaId { get; private set; }

    public string CinemaName { get; private set; } = string.Empty;

    public Guid ScreenId { get; private set; }

    public string ScreenCode { get; private set; } = string.Empty;

    public ScreenType ScreenType { get; private set; }

    public Guid ShowTimeId { get; private set; }

    public DateOnly ShowDate { get; private set; }

    public DateTimeOffset StartTime { get; private set; }

    public int TicketCount { get; private set; }

    public decimal TicketTotalPrice { get; private set; }

    public decimal ConcessionTotalPrice { get; private set; }

    public decimal TotalPrice { get; private set; }

    public BookingStatus BookingStatus { get; private set; }

    public DateTimeOffset? PaymentDeadlineAt { get; private set; }

    public DateTimeOffset? ConfirmedAt { get; private set; }

    public string BookingCode { get; private set; } = string.Empty;

    public string? CheckInCode { get; private set; }

    private readonly List<BookingConcession> _bookingConcessions = new();

    public IReadOnlyCollection<BookingConcession> BookingConcessions => _bookingConcessions.AsReadOnly();

    private readonly List<BookingTicket> _bookingTickets = new();

    public IReadOnlyCollection<BookingTicket> BookingTickets => _bookingTickets.AsReadOnly();

    private readonly List<PaymentAttempt> _paymentAttempts = new();

    public IReadOnlyCollection<PaymentAttempt> PaymentAttempts => _paymentAttempts.AsReadOnly();

    public static Booking Create(
        Guid userId, string userFullName, string userEmail,
        Guid movieId, string movieName,
        Guid cinemaId, string cinemaName,
        Guid screenId, string screenCode, ScreenType screenType,
        Guid showTimeId, DateOnly showDate, DateTimeOffset startTime)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User ID is required.");

        if (string.IsNullOrWhiteSpace(userFullName))
            throw new DomainException("User full name is required.");

        if (string.IsNullOrWhiteSpace(userEmail))
            throw new DomainException("User email is required.");

        if (movieId == Guid.Empty)
            throw new DomainException("Movie ID is required.");

        if (string.IsNullOrWhiteSpace(movieName))
            throw new DomainException("Movie name is required.");

        if (cinemaId == Guid.Empty)
            throw new DomainException("Cinema ID is required.");

        if (string.IsNullOrWhiteSpace(cinemaName))
            throw new DomainException("Cinema name is required.");

        if (screenId == Guid.Empty)
            throw new DomainException("Screen ID is required.");

        if (string.IsNullOrWhiteSpace(screenCode))
            throw new DomainException("Screen code is required.");

        if (showTimeId == Guid.Empty)
            throw new DomainException("ShowTime ID is required.");

        if (startTime == default)
            throw new DomainException("ShowTime start time is required.");

        var booking = new Booking
        {
            UserId = userId,
            UserFullName = userFullName,
            UserEmail = userEmail,
            MovieId = movieId,
            MovieName = movieName,
            CinemaId = cinemaId,
            CinemaName = cinemaName,
            ScreenId = screenId,
            ScreenCode = screenCode,
            ScreenType = screenType,
            ShowTimeId = showTimeId,
            ShowDate = showDate,
            StartTime = startTime,
            BookingStatus = BookingStatus.Pending,
            BookingCode = GenerateBookingCode()
        };

        return booking;
    }

    public void AddConcession(Concession concession, int quantity)
    {
        if (BookingStatus != BookingStatus.Pending)
            throw new DomainException("Items can only be added to a pending booking.");

        if (_bookingConcessions.Any(x => x.ConcessionId == concession.Id))
            throw new DomainException("Concession already added.");

        if (!concession.IsActive)
            throw new DomainException("Concession is not available.");

        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero.");

        var bookingConcession = BookingConcession.Create(
            Id,
            concession.Id,
            concession.Name,
            concession.Price,
            quantity);

        _bookingConcessions.Add(bookingConcession);

        ConcessionTotalPrice += bookingConcession.UnitPrice * bookingConcession.Quantity;

        RecalculateTotalPrice();
    }

    public void AddTicket(ShowTimeSeat seat)
    {
        if (BookingStatus != BookingStatus.Pending)
            throw new DomainException("Tickets can only be added to a pending booking.");

        if (seat.ShowTimeId != ShowTimeId)
            throw new DomainException("Seat does not belong to this showtime.");

        if (seat.Status != ShowTimeSeatStatus.Locked)
            throw new DomainException($"Seat {seat.SeatCode} is not locked.");

        if (seat.LockedBy != UserId)
            throw new DomainException($"Seat {seat.SeatCode} is not locked by this user.");

        if (seat.BookingId != Id)
            throw new DomainException($"Seat {seat.SeatCode} is not reserved for this booking.");

        if (seat.LockedUntil is null || seat.LockedUntil <= DateTimeOffset.UtcNow)
            throw new DomainException($"Seat {seat.SeatCode} lock has expired.");

        if (_bookingTickets.Any(x => x.ShowTimeSeatId == seat.Id))
            throw new DomainException($"Seat {seat.SeatCode} already exists.");

        var bookingTicket = BookingTicket.Create(
            seat.Id,
            Id,
            seat.SeatCode,
            seat.Price,
            seat.Row,
            seat.Column
        );

        _bookingTickets.Add(bookingTicket);

        TicketCount++;
        TicketTotalPrice += bookingTicket.Price;

        RecalculateTotalPrice();
    }

    private void RecalculateTotalPrice()
    {
        TotalPrice = TicketTotalPrice + ConcessionTotalPrice;
    }

    public PaymentAttempt AddPaymentAttempt(
        PaymentMethod method,
        DateTimeOffset paymentExpiresAt)
    {
        return AddPaymentAttempt(method, paymentExpiresAt, DateTimeOffset.UtcNow);
    }

    public PaymentAttempt AddPaymentAttempt(
        PaymentMethod method,
        DateTimeOffset paymentExpiresAt,
        DateTimeOffset now)
    {
        if (BookingStatus != BookingStatus.Pending)
            throw new DomainException("Only a pending booking can start a payment attempt.");

        if (TicketCount == 0)
            throw new DomainException("Booking must contain at least one ticket.");

        if (_paymentAttempts.Any(x => x.Status == PaymentAttemptStatus.Pending))
            throw new DomainException("A payment attempt is already pending.");

        if (_paymentAttempts.Count > 0 &&
            (PaymentDeadlineAt is null || PaymentDeadlineAt <= now))
            throw new DomainException("The payment retry window has expired.");

        PaymentDeadlineAt = paymentExpiresAt;
        var attempt = PaymentAttempt.Create(Id, method, TotalPrice);
        _paymentAttempts.Add(attempt);
        return attempt;
    }

    public void InitializePaymentAttempt(
        Guid paymentAttemptId,
        string gatewayTransactionId,
        string paymentUrl)
    {
        GetPaymentAttempt(paymentAttemptId)
            .InitializeGateway(gatewayTransactionId, paymentUrl);
    }

    public void MarkPaymentAttemptSuccessful(Guid paymentAttemptId)
    {
        var paymentAttempt = GetPaymentAttempt(paymentAttemptId);
        if (paymentAttempt.Status == PaymentAttemptStatus.Success
            && BookingStatus == BookingStatus.Confirmed)
        {
            return;
        }

        if (BookingStatus != BookingStatus.Pending)
            throw new DomainException("Booking is not pending.");

        paymentAttempt.MarkSuccess();
        Confirm();
    }

    public void MarkPaymentAttemptFailed(
        Guid paymentAttemptId,
        string? failureReason)
    {
        GetPaymentAttempt(paymentAttemptId).MarkFailed(failureReason);
    }

    public void MarkPaymentAttemptExpired(Guid paymentAttemptId, DateTimeOffset retryExpiresAt)
    {
        var attempt = GetPaymentAttempt(paymentAttemptId);
        if (attempt.Status != PaymentAttemptStatus.Pending)
            return;

        attempt.MarkExpired();
        PaymentDeadlineAt = retryExpiresAt;
    }

    public bool ExpirePaymentRetryWindow(DateTimeOffset now)
    {
        if (BookingStatus != BookingStatus.Pending)
            return false;

        if (PaymentDeadlineAt is null || PaymentDeadlineAt > now)
            return false;

        Expire();
        return true;
    }

    public bool CanRetryPayment(DateTimeOffset now)
    {
        return BookingStatus == BookingStatus.Pending
            && PaymentDeadlineAt > now
            && GetPendingPaymentAttempt() is null;
    }

    public void CancelPendingPaymentAttempt()
    {
        GetPendingPaymentAttempt()?.MarkCancelled();
    }

    private PaymentAttempt GetPaymentAttempt(Guid paymentAttemptId)
    {
        return _paymentAttempts.FirstOrDefault(x => x.Id == paymentAttemptId)
            ?? throw new DomainException($"Payment attempt '{paymentAttemptId}' was not found.");
    }

    public PaymentAttempt? GetPaymentAttemptByGatewayTransactionId(string gatewayTransactionId)
    {
        return _paymentAttempts
            .FirstOrDefault(x => x.GatewayTransactionId == gatewayTransactionId);
    }

    public PaymentAttempt? GetPendingPaymentAttempt()
    {
        return _paymentAttempts
            .FirstOrDefault(x => x.Status == PaymentAttemptStatus.Pending);
    }

    public void Confirm()
    {
        if (BookingStatus != BookingStatus.Pending)
            throw new DomainException("Booking is not pending.");

        if (!_paymentAttempts.Any(x => x.Status == PaymentAttemptStatus.Success))
            throw new DomainException("Booking must have a successful payment attempt before confirmation.");

        BookingStatus = BookingStatus.Confirmed;
        ConfirmedAt = DateTimeOffset.UtcNow;
        PaymentDeadlineAt = null;

        CheckInCode = GenerateCheckInCode();
    }

    public void CheckIn()
    {
        if (BookingStatus != BookingStatus.Confirmed)
            throw new DomainException("Booking is not confirmed.");

        BookingStatus = BookingStatus.CheckedIn;
    }

    public void Cancel()
    {
        if (BookingStatus is BookingStatus.Cancelled or BookingStatus.Expired)
            return;

        if (BookingStatus == BookingStatus.Confirmed || BookingStatus == BookingStatus.CheckedIn)
            throw new DomainException("Confirmed or checked-in booking cannot be cancelled.");

        BookingStatus = BookingStatus.Cancelled;
        PaymentDeadlineAt = null;
    }

    public void Expire()
    {
        if (BookingStatus == BookingStatus.Expired)
            return;

        if (BookingStatus == BookingStatus.Confirmed || BookingStatus == BookingStatus.CheckedIn)
            throw new DomainException("Confirmed or checked-in booking cannot be expired.");

        BookingStatus = BookingStatus.Expired;
        PaymentDeadlineAt = null;
    }

    public static string GenerateBookingCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var timestamp = DateTimeOffset.UtcNow.ToString(
            "yyyyMMddHHmmssfff",
            CultureInfo.InvariantCulture);

        return $"BK{timestamp}{RandomNumberGenerator.GetString(chars, 8)}";
    }

    private static string GenerateCheckInCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        return RandomNumberGenerator.GetString(chars, 10);
    }
}

