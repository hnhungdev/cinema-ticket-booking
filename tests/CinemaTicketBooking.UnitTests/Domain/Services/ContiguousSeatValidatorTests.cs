using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;
using CinemaTicketBooking.Domain.Services;

namespace CinemaTicketBooking.UnitTests.Domain.Services;

public class ContiguousSeatValidatorTests
{
    private readonly Guid _showTimeId = Guid.NewGuid();

    private ShowTimeSeat CreateSeat(
        int row,
        int column,
        string seatCode,
        SeatType seatType = SeatType.Regular,
        int colSpan = 1)
    {
        return ShowTimeSeat.Create(
            _showTimeId,
            Guid.NewGuid(),
            seatCode,
            row,
            column,
            colSpan,
            seatType,
            ShowTimeSeatStatus.Available,
            price: 80_000m);
    }

    [Fact]
    public void Validate_WhenSingleSeatSelected_ShouldSucceed()
    {
        // Arrange
        var a1 = CreateSeat(1, 1, "A1");
        var seats = new List<ShowTimeSeat> { a1 };

        // Act
        var act = () => ContiguousSeatValidator.Validate(seats, [a1.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenNoSeatsSelected_ShouldSucceed()
    {
        // Arrange
        var a1 = CreateSeat(1, 1, "A1");
        var seats = new List<ShowTimeSeat> { a1 };

        // Act
        var act = () => ContiguousSeatValidator.Validate(seats, []);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenAdjacentSeatsInSameRowSelected_ShouldSucceed()
    {
        // Arrange: A2(2), A3(3), A4(4)
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3");
        var a4 = CreateSeat(1, 4, "A4");
        var seats = new List<ShowTimeSeat> { a2, a3, a4 };

        // Act: User selects A2, A3, A4 (continuous)
        var act = () => ContiguousSeatValidator.Validate(seats, [a2.Id, a3.Id, a4.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSeatsInSameRowHaveGap_ShouldThrowDomainException()
    {
        // Arrange: A1(1), A2(2), A3(3)
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3");
        var seats = new List<ShowTimeSeat> { a1, a2, a3 };

        // Act: User selects A1 and A3 (skipping A2)
        var act = () => ContiguousSeatValidator.Validate(seats, [a1.Id, a3.Id]);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Selected seats in row 'A' must be contiguous. There is a gap between 'A1' and 'A3'.");
    }

    [Fact]
    public void Validate_WhenMultipleRowsSelectedAndEachRowIsContiguous_ShouldSucceed()
    {
        // Arrange: Row 1: A1, A2; Row 2: B3, B4, B5
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2");
        var b3 = CreateSeat(2, 3, "B3");
        var b4 = CreateSeat(2, 4, "B4");
        var b5 = CreateSeat(2, 5, "B5");
        var seats = new List<ShowTimeSeat> { a1, a2, b3, b4, b5 };

        // Act: User selects [A1, A2] and [B3, B4, B5]
        var act = () => ContiguousSeatValidator.Validate(seats, [a1.Id, a2.Id, b3.Id, b4.Id, b5.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenOneRowHasGapAmongMultipleRows_ShouldThrowDomainException()
    {
        // Arrange: Row 1: A1, A2 (contiguous); Row 2: B1, B3 (gap!)
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2");
        var b1 = CreateSeat(2, 1, "B1");
        var b2 = CreateSeat(2, 2, "B2");
        var b3 = CreateSeat(2, 3, "B3");
        var seats = new List<ShowTimeSeat> { a1, a2, b1, b2, b3 };

        // Act: User selects A1, A2, B1, B3
        var act = () => ContiguousSeatValidator.Validate(seats, [a1.Id, a2.Id, b1.Id, b3.Id]);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Selected seats in row 'B' must be contiguous. There is a gap between 'B1' and 'B3'.");
    }

    [Fact]
    public void Validate_WhenSweetBoxAndAdjacentSeatSelected_ShouldSucceed()
    {
        // Arrange: SweetBox B1-B2(col 1, span 2) and B3(col 3, span 1)
        var sweetBox = CreateSeat(2, 1, "B1-B2", seatType: SeatType.SweetBox, colSpan: 2);
        var b3 = CreateSeat(2, 3, "B3");
        var seats = new List<ShowTimeSeat> { sweetBox, b3 };

        // Act: User selects SweetBox and adjacent seat B3 (1 + 2 == 3)
        var act = () => ContiguousSeatValidator.Validate(seats, [sweetBox.Id, b3.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSweetBoxAndNonAdjacentSeatSelected_ShouldThrowDomainException()
    {
        // Arrange: SweetBox B1-B2(col 1, span 2), B3(col 3), B4(col 4)
        var sweetBox = CreateSeat(2, 1, "B1-B2", seatType: SeatType.SweetBox, colSpan: 2);
        var b3 = CreateSeat(2, 3, "B3");
        var b4 = CreateSeat(2, 4, "B4");
        var seats = new List<ShowTimeSeat> { sweetBox, b3, b4 };

        // Act: User selects SweetBox and B4 (skipping B3: col 1 + 2 = 3 != 4)
        var act = () => ContiguousSeatValidator.Validate(seats, [sweetBox.Id, b4.Id]);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Selected seats in row 'B' must be contiguous. There is a gap between 'B1-B2' and 'B4'.");
    }
}
