using CinemaTicketBooking.Application.Features.ShowTimes.Commands;
using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;
using FluentValidation.TestHelper;

namespace CinemaTicketBooking.UnitTests.Application.Validators;

public class ShowTimeValidatorTests
{
    private readonly CreateShowTimeCommandValidator _createShowTimeValidator = new();
    private readonly LockShowTimeSeatsValidator _lockSeatsValidator = new();

    [Fact]
    public void CreateShowTime_WhenValid_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var command = new CreateShowTimeCommand(new CreateShowTimeDto(
            MovieId: Guid.NewGuid(),
            ScreenId: Guid.NewGuid(),
            StartAt: DateTimeOffset.UtcNow.AddDays(2)
        ));

        // Act
        var result = _createShowTimeValidator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CreateShowTime_WhenMovieIdIsEmpty_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateShowTimeCommand(new CreateShowTimeDto(
            MovieId: Guid.Empty,
            ScreenId: Guid.NewGuid(),
            StartAt: DateTimeOffset.UtcNow.AddDays(2)
        ));

        // Act
        var result = _createShowTimeValidator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Dto.MovieId)
            .WithErrorMessage("Movie ID is required.");
    }

    [Fact]
    public void LockShowTimeSeats_WhenValidBetweenOneAndEightSeats_ShouldPass()
    {
        // Arrange
        var seatIds = Enumerable.Range(1, 4).Select(_ => Guid.NewGuid()).ToList();
        var command = new LockShowTimeSeatsCommand(Guid.NewGuid(), seatIds, Guid.NewGuid());

        // Act
        var result = _lockSeatsValidator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void LockShowTimeSeats_WhenMoreThanEightSeats_ShouldHaveValidationError()
    {
        // Arrange: 9 seats (exceeds maximum allowed 8 seats)
        var seatIds = Enumerable.Range(1, 9).Select(_ => Guid.NewGuid()).ToList();
        var command = new LockShowTimeSeatsCommand(Guid.NewGuid(), seatIds, Guid.NewGuid());

        // Act
        var result = _lockSeatsValidator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SeatIds)
            .WithErrorMessage("You can lock between 1 and 8 seats at a time.");
    }

    [Fact]
    public void LockShowTimeSeats_WhenSeatsListIsEmpty_ShouldHaveValidationError()
    {
        // Arrange
        var command = new LockShowTimeSeatsCommand(Guid.NewGuid(), [], Guid.NewGuid());

        // Act
        var result = _lockSeatsValidator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SeatIds);
    }
}
