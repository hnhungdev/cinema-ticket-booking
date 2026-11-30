using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;
using CinemaTicketBooking.Application.Common.Options;

namespace CinemaTicketBooking.Application.Features.Bookings.Commands;

public class VerifyPaymentCommand : ICommand<VerifyPaymentResponse>
{
    public string GatewayTransactionId { get; set; } = string.Empty;

    public Dictionary<string, string> GatewayResponseParams { get; set; } = [];
}

public class VerifyPaymentHandler(
    IUnitOfWork uow,
    IPaymentServiceFactory paymentServiceFactory,
    BookingTimingOptions timingOptions)
    : ICommandHandler<VerifyPaymentCommand, VerifyPaymentResponse>
{
    public async Task<VerifyPaymentResponse> Handle(VerifyPaymentCommand command, CancellationToken ct)
    {
        var booking = await uow.Bookings
            .GetByGatewayTransactionIdAsync(command.GatewayTransactionId, ct)
            ?? throw new NotFoundException($"Payment transaction '{command.GatewayTransactionId}' was not found.");
            
        var transaction = booking.GetPaymentAttemptByGatewayTransactionId(command.GatewayTransactionId)
            ?? throw new NotFoundException($"Payment transaction '{command.GatewayTransactionId}' was not found.");

        var paymentService = paymentServiceFactory
            .GetService(transaction.Method);

        var confirmResult = await paymentService.ConfirmPaymentAsync(
            new ConfirmPaymentRequest(
                BookingId: transaction.BookingId,
                GatewayTransactionId: command.GatewayTransactionId,
                GatewayResponseParams: command.GatewayResponseParams,
                ExpectedAmount: transaction.Amount),
            ct);

        if (!confirmResult.IsVerified)
        {
            return new VerifyPaymentResponse(
                BookingId: transaction.BookingId,
                PaymentTransactionId: transaction.Id,
                IsSuccess: false,
                CheckinQrCode: null,
                Status: transaction.Status.ToString(),
                ErrorMessage: confirmResult.ErrorMessage ?? "Invalid payment callback.",
                IsVerified: false);
        }

        if (transaction.Status != PaymentAttemptStatus.Pending)
        {
            return new VerifyPaymentResponse(
                BookingId: transaction.BookingId,
                PaymentTransactionId: transaction.Id,
                IsSuccess: transaction.Status == PaymentAttemptStatus.Success,
                CheckinQrCode: null,
                Status: transaction.Status.ToString(),
                ErrorMessage: transaction.FailureReason,
                IsVerified: true);
        }

        var selectedSeatIds = booking.BookingTickets
            .Select(x => x.ShowTimeSeatId)
            .ToList();
        
        var showTime = await uow.ShowTimes.GetByIdWithSeatsAsync(booking.ShowTimeId, selectedSeatIds, ct)
            ?? throw new NotFoundException($"ShowTime '{booking.ShowTimeId}' was not found.");

        var amountMismatch = confirmResult.IsSuccess
                             && confirmResult.Amount != transaction.Amount;
        if (!confirmResult.IsSuccess || amountMismatch)
        {
            var now = DateTimeOffset.UtcNow;
            var retryExpiresAt = now.AddMinutes(timingOptions.PaymentSeatHoldMinutes);
            var failureReason = amountMismatch
                ? "Verified payment amount does not match the payment attempt."
                : confirmResult.ErrorMessage;
            booking.MarkPaymentAttemptFailed(transaction.Id, failureReason);

            if (booking.BookingStatus == BookingStatus.Pending &&
                showTime.CanBooking &&
                showTime.AreSeatsReservedByBooking(
                    selectedSeatIds,
                    booking.UserId,
                    booking.Id,
                    now))
            {
                foreach (var seatId in selectedSeatIds)
                    showTime.ExtendSeatLock(
                        seatId,
                        booking.UserId,
                        booking.Id,
                        now,
                        retryExpiresAt);
            }
            else
            {
                booking.Expire();
                showTime.ReleaseSeatsForBookingIfLocked(
                    selectedSeatIds,
                    booking.UserId,
                    booking.Id);
            }

            await uow.SaveChangesAsync(ct);

            return new VerifyPaymentResponse(
                BookingId: booking.Id,
                PaymentTransactionId: transaction.Id,
                IsSuccess: false,
                CheckinQrCode: null,
                Status: PaymentAttemptStatus.Failed.ToString(),
                ErrorMessage: failureReason,
                IsVerified: true);
        }

        if (!showTime.AreSeatsReservedByBooking(
                selectedSeatIds,
                booking.UserId,
                booking.Id,
                DateTimeOffset.UtcNow))
        {
            const string reservationFailureReason =
                "Payment was verified, but the seat reservation is no longer available. A refund may be required.";
            booking.MarkPaymentAttemptFailed(transaction.Id, reservationFailureReason);
            booking.Expire();
            showTime.ReleaseSeatsForBookingIfLocked(
                selectedSeatIds,
                booking.UserId,
                booking.Id);
            await uow.SaveChangesAsync(ct);

            return new VerifyPaymentResponse(
                BookingId: booking.Id,
                PaymentTransactionId: transaction.Id,
                IsSuccess: false,
                CheckinQrCode: null,
                Status: PaymentAttemptStatus.Failed.ToString(),
                ErrorMessage: reservationFailureReason,
                IsVerified: true);
        }

        booking.MarkPaymentAttemptSuccessful(transaction.Id);

        showTime.MarkSeatsAsSold(booking.Id, booking.UserId, selectedSeatIds);

        await uow.SaveChangesAsync(ct);

        return new VerifyPaymentResponse(
            BookingId: booking.Id,
            PaymentTransactionId: transaction.Id,
            IsSuccess: true,
            CheckinQrCode: booking.CheckInCode,
            Status: PaymentAttemptStatus.Success.ToString(),
            IsVerified: true);
    }
}

public class VerifyPaymentCommandValidator : AbstractValidator<VerifyPaymentCommand>
{
    public VerifyPaymentCommandValidator()
    {
        RuleFor(x => x.GatewayTransactionId)
            .NotEmpty()
            .WithMessage("Gateway transaction ID is required.");

        RuleFor(x => x.GatewayResponseParams)
            .NotNull()
            .WithMessage("Gateway response parameters are required.");
    }
}