using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class SeatTests
{
    private readonly Guid _screenId = Guid.NewGuid();

    [Theory]
    [InlineData(SeatType.Regular, 1)]
    [InlineData(SeatType.VIP, 1)]
    [InlineData(SeatType.SweetBox, 2)]
    public void Create_ShouldAssignCorrectColSpanBasedOnSeatType(SeatType seatType, int expectedColSpan)
    {
        // Act
        var seat = Seat.Create(_screenId, "A1", row: 1, column: 1, seatType);

        // Assert
        seat.Should().NotBeNull();
        seat.ScreenId.Should().Be(_screenId);
        seat.SeatCode.Should().Be("A1");
        seat.Row.Should().Be(1);
        seat.Column.Should().Be(1);
        seat.Type.Should().Be(seatType);
        seat.ColSpan.Should().Be(expectedColSpan);
        seat.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Create_WhenScreenIdIsEmpty_ShouldThrowDomainException()
    {
        // Act
        var act = () => Seat.Create(Guid.Empty, "A1", 1, 1, SeatType.Regular);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Screen ID is required.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WhenSeatCodeIsEmpty_ShouldThrowDomainException(string code)
    {
        // Act
        var act = () => Seat.Create(_screenId, code, 1, 1, SeatType.Regular);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Seat code cannot be empty.");
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    public void Create_WhenRowNonPositive_ShouldThrowDomainException(int row, int col)
    {
        // Act
        var act = () => Seat.Create(_screenId, "A1", row, col, SeatType.Regular);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Seat row must be greater than zero.");
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void Create_WhenColumnNonPositive_ShouldThrowDomainException(int row, int col)
    {
        // Act
        var act = () => Seat.Create(_screenId, "A1", row, col, SeatType.Regular);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Seat column must be greater than zero.");
    }

    [Fact]
    public void ActivateAndDeactivate_ShouldToggleIsActive()
    {
        // Arrange
        var seat = Seat.Create(_screenId, "A1", 1, 1, SeatType.Regular);
        seat.IsActive.Should().BeTrue();

        // Act & Assert
        seat.Deactivate();
        seat.IsActive.Should().BeFalse();

        seat.Activate();
        seat.IsActive.Should().BeTrue();
    }
}
