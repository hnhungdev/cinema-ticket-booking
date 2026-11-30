using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Dtos;
using CinemaTicketBooking.Application.Features.Payments.Services;
using CinemaTicketBooking.Application.Common.Options;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.Application.Features.Bookings.Command;

public sealed record CreateBookingCommand(Guid CustomerId, CreateBookingDto Dto) : ICommand<CreateBookingResponse>;

public class CreateBookingValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithMessage("Customer ID is required.");

        RuleFor(x => x.Dto)
            .NotNull()
            .WithMessage("Booking DTO is required.")
            .DependentRules(() =>
            {
                RuleFor(x => x.Dto.ShowTimeId)
                    .NotEmpty()
                    .WithMessage("ShowTime ID is required.");

                RuleFor(x => x.Dto.SelectedSeatIds)
                    .NotEmpty()
                    .WithMessage("At least one seat must be selected.")
                    .Must(x => x.Count <= 8)
                    .WithMessage("You can book a maximum of 8 seats per booking.")
                    .Must(x => x.Distinct().Count() == x.Count)
                    .WithMessage("Duplicate seat IDs are not allowed.");

                RuleFor(x => x.Dto.PaymentMethod)
                    .Must(x => Enum.TryParse<PaymentMethod>(x, true, out _))
                    .WithMessage("Invalid payment method.");

                RuleForEach(x => x.Dto.Concessions)
                    .ChildRules(concession =>
                    {
                        concession.RuleFor(x => x.ConcessionId)
                            .NotEmpty()
                            .WithMessage("Concession ID is required.");

                        concession.RuleFor(x => x.Quantity)
                            .GreaterThan(0)
                            .WithMessage("Concession quantity must be greater than zero.");
                    });
            });
    }
}

public class CreateBookingHandler(
    IUnitOfWork uow,
    IIdentityService identityService,
    IPaymentServiceFactory paymentServiceFactory,
    BookingTimingOptions timingOptions)
    : ICommandHandler<CreateBookingCommand, CreateBookingResponse>
{
    private readonly BookingTimingOptions _timingOptions = timingOptions;

    public async Task<CreateBookingResponse> Handle(
        CreateBookingCommand command,
        CancellationToken ct)
    {
        var method = Enum.Parse<PaymentMethod>(command.Dto.PaymentMethod, true);

        var now = DateTimeOffset.UtcNow;

        var user = await identityService.GetUserInfoAsync(command.CustomerId, ct)
            ?? throw new NotFoundException($"User with ID '{command.CustomerId}' was not found.");

        var selectedSeatIds = command.Dto.SelectedSeatIds.ToList();

        var showTime = await uow.ShowTimes.GetByIdWithAllSeatsAsync(command.Dto.ShowTimeId, ct)
            ?? throw new NotFoundException($"ShowTime with ID '{command.Dto.ShowTimeId}' was not found.");

        var selectedSeats = showTime.Seats.Where(s => selectedSeatIds.Contains(s.Id)).ToList();

        if (selectedSeats.Count != selectedSeatIds.Count)
            throw new ClientValidationException("One or more selected seats are not available for booking.");

        if (selectedSeats.Any(seat =>
                seat.Status != ShowTimeSeatStatus.Locked ||
                seat.LockedBy != command.CustomerId ||
                seat.LockedUntil is null ||
                seat.LockedUntil <= now ||
                seat.BookingId is not null))
        {
            throw new ClientValidationException(
                "One or more selected seats are no longer available for a new booking.");
        }

        if (!showTime.CanBooking)
            throw new ClientValidationException("ShowTime is not bookable.");

        try
        {
            showTime.ValidateContiguousSeats(selectedSeatIds);
            showTime.ValidateOrphanSeats(selectedSeatIds);
        }
        catch (DomainException ex)
        {
            throw new ClientValidationException(ex.Message);
        }

        var movie = await uow.Movies.GetByIdAsync(showTime.MovieId, ct)
            ?? throw new NotFoundException($"Movie with ID '{showTime.MovieId}' was not found.");

        var screen = await uow.Screens.GetByIdAsync(showTime.ScreenId, ct)
            ?? throw new NotFoundException($"Screen with ID '{showTime.ScreenId}' was not found.");

        var cinema = await uow.Cinemas.GetByIdAsync(screen.CinemaId, ct)
            ?? throw new NotFoundException($"Cinema with ID '{screen.CinemaId}' was not found.");

        var booking = Booking.Create(
            userId: command.CustomerId,
            userFullName: user.FullName,
            userEmail: user.Email,
            movieId: movie.Id,
            movieName: movie.Name,
            cinemaId: cinema.Id,
            cinemaName: cinema.Name,
            screenId: screen.Id,
            screenCode: screen.Code,
            screenType: screen.Type,
            showTimeId: showTime.Id,
            showDate: showTime.ShowDate,
            startTime: showTime.StartAt
        );

        foreach (var seat in selectedSeats)
        {
            showTime.ExtendSeatLock(
                seat.Id,
                command.CustomerId,
                booking.Id,
                now,
                now.AddMinutes(_timingOptions.PaymentSeatHoldMinutes));

            booking.AddTicket(seat);
        }

        if (command.Dto.Concessions.Count > 0)
        {
            var concessionIds = command.Dto.Concessions
                .Select(x => x.ConcessionId)
                .Distinct()
                .ToList();

            var concessions = await uow.Concessions.GetByIdsAsync(concessionIds, ct);

            if (concessions.Count != concessionIds.Count)
            {
                throw new ClientValidationException(
                    "One or more selected concessions no longer exist.");
            }

            var concessionMap = concessions.ToDictionary(x => x.Id);

            foreach (var item in command.Dto.Concessions)
            {
                booking.AddConcession(
                    concessionMap[item.ConcessionId],
                    item.Quantity);
            }
        }

        uow.Bookings.Add(booking);

        var paymentExpiresAt = now.AddMinutes(_timingOptions.PaymentExpirationMinutes);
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
            booking.MarkPaymentAttemptFailed(transaction.Id, paymentResult.ErrorMessage);

            booking.Cancel();

            showTime.ReleaseSeatsForBookingIfLocked(
                selectedSeatIds,
                command.CustomerId,
                booking.Id);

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
