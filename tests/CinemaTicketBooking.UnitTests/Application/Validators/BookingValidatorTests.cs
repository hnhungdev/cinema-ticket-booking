using CinemaTicketBooking.Application.Common.Behaviors;
using CinemaTicketBooking.Application.Common.Pagination;
using CinemaTicketBooking.Application.Features.Bookings.Command;
using CinemaTicketBooking.Application.Features.Bookings.Commands;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.Bookings.Queries;
using FluentValidation.TestHelper;
using MediatR;

namespace CinemaTicketBooking.UnitTests.Application.Validators;

public class BookingValidatorTests
{
    private readonly CreateBookingValidator _validator = new();

    [Fact]
    public void CheckInValidator_WhenCodeIsEmpty_ShouldHaveValidationError()
    {
        var result = new CheckInBookingValidator()
            .TestValidate(new CheckInBookingCommand(" "));

        result.ShouldHaveValidationErrorFor(x => x.Code)
            .WithErrorMessage("Check-in or booking code is required.");
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 101)]
    public async Task GetPagedBookingsHandler_WhenPagingIsOutOfRange_ShouldRejectQuery(
        int pageNumber,
        int pageSize)
    {
        var query = new GetPagedBookingsQuery(pageNumber, pageSize, null, null, null, null);
        var behavior = new ValidationBehavior<
            GetPagedBookingsQuery,
            PagedResult<AdminBookingDto>>([new GetPagedBookingsValidator()]);

        RequestHandlerDelegate<PagedResult<AdminBookingDto>> next =
            () => throw new InvalidOperationException("The handler should not run.");

        Func<Task> act = () => behavior.Handle(query, next, CancellationToken.None);

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
    }

    [Fact]
    public void Validate_WhenCommandIsValid_ShouldNotHaveAnyValidationErrors()
    {
        // Arrange
        var command = new CreateBookingCommand(
            CustomerId: Guid.NewGuid(),
            Dto: new CreateBookingDto(
                ShowTimeId: Guid.NewGuid(),
                SelectedSeatIds: [Guid.NewGuid(), Guid.NewGuid()],
                Concessions: [new SelectedConcessionDto(Guid.NewGuid(), 2)],
                PaymentMethod: "VnPay"
            ));

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WhenCustomerIdIsEmpty_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBookingCommand(
            CustomerId: Guid.Empty,
            Dto: new CreateBookingDto(
                ShowTimeId: Guid.NewGuid(),
                SelectedSeatIds: [Guid.NewGuid()],
                Concessions: [],
                PaymentMethod: "VnPay"
            ));

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.CustomerId)
            .WithErrorMessage("Customer ID is required.");
    }

    [Fact]
    public void Validate_WhenSelectedSeatIdsContainsDuplicates_ShouldHaveValidationError()
    {
        // Arrange
        var seatId = Guid.NewGuid();
        var command = new CreateBookingCommand(
            CustomerId: Guid.NewGuid(),
            Dto: new CreateBookingDto(
                ShowTimeId: Guid.NewGuid(),
                SelectedSeatIds: [seatId, seatId], // Duplicate!
                Concessions: [],
                PaymentMethod: "VnPay"
            ));

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Dto.SelectedSeatIds)
            .WithErrorMessage("Duplicate seat IDs are not allowed.");
    }

    [Theory]
    [InlineData("InvalidMethod")]
    [InlineData("Bitcoin")]
    [InlineData("")]
    public void Validate_WhenPaymentMethodInvalid_ShouldHaveValidationError(string method)
    {
        // Arrange
        var command = new CreateBookingCommand(
            CustomerId: Guid.NewGuid(),
            Dto: new CreateBookingDto(
                ShowTimeId: Guid.NewGuid(),
                SelectedSeatIds: [Guid.NewGuid()],
                Concessions: [],
                PaymentMethod: method
            ));

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Dto.PaymentMethod)
            .WithErrorMessage("Invalid payment method.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WhenConcessionQuantityNonPositive_ShouldHaveValidationError(int quantity)
    {
        // Arrange
        var command = new CreateBookingCommand(
            CustomerId: Guid.NewGuid(),
            Dto: new CreateBookingDto(
                ShowTimeId: Guid.NewGuid(),
                SelectedSeatIds: [Guid.NewGuid()],
                Concessions: [new SelectedConcessionDto(Guid.NewGuid(), quantity)],
                PaymentMethod: "VnPay"
            ));

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveAnyValidationError()
            .WithErrorMessage("Concession quantity must be greater than zero.");
    }

    [Fact]
    public void Validate_WhenMoreThanEightSeatsSelected_ShouldHaveValidationError()
    {
        // Arrange: 9 seats
        var seatIds = Enumerable.Range(1, 9).Select(_ => Guid.NewGuid()).ToList();
        var command = new CreateBookingCommand(
            CustomerId: Guid.NewGuid(),
            Dto: new CreateBookingDto(
                ShowTimeId: Guid.NewGuid(),
                SelectedSeatIds: seatIds,
                Concessions: [],
                PaymentMethod: "VnPay"
            ));

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Dto.SelectedSeatIds)
            .WithErrorMessage("You can book a maximum of 8 seats per booking.");
    }
}
