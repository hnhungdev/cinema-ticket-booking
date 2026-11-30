using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;
using CinemaTicketBooking.Application.Common.Options;

namespace CinemaTicketBooking.Application.Features.Bookings.Commands;

public sealed record RetryPaymentCommand(Guid CustomerId, Guid BookingId, RetryPaymentDto Dto) : ICommand<CreateBookingResponse>;

public class RetryPaymentHandler(
    IUnitOfWork uow,
    IPaymentServiceFactory paymentServiceFactory,
    BookingTimingOptions timingOptions)
    : ICommandHandler<RetryPaymentCommand, CreateBookingResponse>
{
    public async Task<CreateBookingResponse> Handle(RetryPaymentCommand command,
        CancellationToken ct)
    {
        var method = Enum.Parse<PaymentMethod>(command.Dto.PaymentMethod, true);

        var now = DateTimeOffset.UtcNow;

        var booking = await uow.Bookings.GetByIdWithTicketsAndConcessionsAsync(command.BookingId, ct)
            ?? throw new NotFoundException($"Booking with ID '{command.BookingId}' was not found.");

        if (booking.UserId != command.CustomerId)
            throw new ClientValidationException("Booking does not belong to the current customer.");

        if (!booking.CanRetryPayment(now))
            throw new ClientValidationException("The booking is not eligible for another payment attempt.");

        var selectedSeatIds = booking.BookingTickets
            .Select(x => x.ShowTimeSeatId)
            .Distinct()
            .ToList();

        var showTime = await uow.ShowTimes.GetByIdWithSeatsAsync(booking.ShowTimeId, selectedSeatIds, ct)
            ?? throw new NotFoundException($"ShowTime with ID '{booking.ShowTimeId}' was not found.");

        if (!showTime.CanBooking)
        {
            booking.Expire();
            showTime.ReleaseSeatsForBookingIfLocked(selectedSeatIds, booking.UserId, booking.Id);
            await uow.SaveChangesAsync(ct);
            throw new ClientValidationException("ShowTime is not bookable.");
        }

        if (!showTime.AreSeatsReservedByBooking(selectedSeatIds, booking.UserId, booking.Id, now))
        {
            booking.Expire();
            showTime.ReleaseSeatsForBookingIfLocked(selectedSeatIds, booking.UserId, booking.Id);
            await uow.SaveChangesAsync(ct);
            throw new ClientValidationException("The booking's seat hold has expired.");
        }

        var seatHoldExpiresAt = now.AddMinutes(timingOptions.PaymentSeatHoldMinutes);
        foreach (var seatId in selectedSeatIds)
            showTime.ExtendSeatLock(seatId, booking.UserId, booking.Id, now, seatHoldExpiresAt);

        var concessionIds = booking.BookingConcessions
            .Select(x => x.ConcessionId)
            .ToList();

        var concessions = await uow.Concessions.GetByIdsAsync(concessionIds, ct);

        if (concessions.Count != concessionIds.Count)
            throw new ClientValidationException("One or more concessions were not found.");

        var paymentExpiresAt = now.AddMinutes(timingOptions.PaymentExpirationMinutes);
        var transaction = booking.AddPaymentAttempt(
            method,
            paymentExpiresAt,
            now);

        await uow.SaveChangesAsync(ct);

        var paymentService = paymentServiceFactory.GetService(method);

        var paymentResult = await paymentService.CreatePaymentAsync(new CreatePaymentRequest(
           BookingId: booking.Id,
           PaymentAttemptId: transaction.Id,
           Amount: booking.TotalPrice,
           OrderDescription: $"Booking {booking.Id}"), ct);

        if (!paymentResult.Success)
        {
            var failureTime = DateTimeOffset.UtcNow;
            var retryExpiresAt = failureTime.AddMinutes(timingOptions.PaymentSeatHoldMinutes);
            booking.MarkPaymentAttemptFailed(
                transaction.Id,
                paymentResult.ErrorMessage);

            if (booking.BookingStatus == BookingStatus.Pending)
            {
                if (showTime.CanBooking &&
                    showTime.AreSeatsReservedByBooking(
                        selectedSeatIds,
                        booking.UserId,
                        booking.Id,
                        failureTime))
                {
                    foreach (var seatId in selectedSeatIds)
                        showTime.ExtendSeatLock(
                            seatId,
                            booking.UserId,
                            booking.Id,
                            failureTime,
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
            }
            else
            {
                showTime.ReleaseSeatsForBookingIfLocked(
                    selectedSeatIds,
                    booking.UserId,
                    booking.Id);
            }

            await uow.SaveChangesAsync(ct);

            throw new ClientValidationException(paymentResult.ErrorMessage!);
        }

        booking.InitializePaymentAttempt(
            transaction.Id,
            gatewayTransactionId: paymentResult.GatewayTransactionId,
            paymentUrl: paymentResult.PaymentUrl);

        await uow.SaveChangesAsync(ct);

        return new CreateBookingResponse(
            BookingId: booking.Id,
            PaymentExpiresAt: paymentExpiresAt,
            TotalPrice: booking.TotalPrice,
            PaymentStatus: transaction.Status,
            PaymentUrl: paymentResult.PaymentUrl,
            RedirectBehavior: paymentResult.RedirectBehavior,
            PaymentTransactionId: transaction.Id,
            GatewayTransactionId: paymentResult.GatewayTransactionId);
    }
}


public class RetryPaymentCommandValidator : AbstractValidator<RetryPaymentCommand>
{
    public RetryPaymentCommandValidator()
    {
        RuleFor(x => x.BookingId)
            .NotEmpty()
            .WithMessage("Booking ID is required.");

        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithMessage("Customer session ID is required.");

        RuleFor(x => x.Dto.PaymentMethod)
            .Must(x => Enum.TryParse<PaymentMethod>(x, true, out _))
            .WithMessage("Invalid payment method.");

    }
}
