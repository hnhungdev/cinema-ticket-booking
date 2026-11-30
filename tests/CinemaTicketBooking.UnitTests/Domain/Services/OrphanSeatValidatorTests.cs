using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;
using CinemaTicketBooking.Domain.Services;

namespace CinemaTicketBooking.UnitTests.Domain.Services;

public class OrphanSeatValidatorTests
{
    private readonly Guid _showTimeId = Guid.NewGuid();

    private ShowTimeSeat CreateSeat(
        int row,
        int column,
        string seatCode,
        SeatType seatType = SeatType.Regular,
        ShowTimeSeatStatus status = ShowTimeSeatStatus.Available,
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
            status,
            price: 80_000m);
    }

    [Fact]
    public void Validate_WhenSelectionLeavesSingleOrphanAtRowStart_ShouldThrowDomainException()
    {
        // Arrange: Row 1 has A1(1), A2(2), A3(3), A4(4)
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3");
        var a4 = CreateSeat(1, 4, "A4");
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4 };

        // Act: User selects A2, A3 -> leaves A1 alone at wall
        var act = () => OrphanSeatValidator.Validate(seats, [a2.Id, a3.Id]);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*leaves an isolated single seat at 'A1'*");
    }

    [Fact]
    public void Validate_WhenSelectionLeavesOnlyOneAvailableSeatAtRowEnd_ShouldSucceed()
    {
        // Arrange: Row 1 has A1(1), A2(2), A3(3), A4(4)
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3");
        var a4 = CreateSeat(1, 4, "A4");
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4 };

        // Act: User selects A1, A2, A3 -> leaves A4 alone at right wall
        var act = () => OrphanSeatValidator.Validate(seats, [a1.Id, a2.Id, a3.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSelectionLeavesSingleOrphanBetweenSoldSeats_ShouldThrowDomainException()
    {
        // Arrange: A1 is Sold, A2, A3, A4, A5 are Available
        var a1 = CreateSeat(1, 1, "A1", status: ShowTimeSeatStatus.Sold);
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3");
        var a4 = CreateSeat(1, 4, "A4");
        var a5 = CreateSeat(1, 5, "A5");
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4, a5 };

        // Act: User selects A3, A4 -> leaves A2 alone between A1 (Sold) and A3 (Selected)
        var act = () => OrphanSeatValidator.Validate(seats, [a3.Id, a4.Id]);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*leaves an isolated single seat at 'A2'*");
    }

    [Fact]
    public void Validate_WhenSelectionLeavesTwoOrMoreAvailableSeatsTogether_ShouldSucceed()
    {
        // Arrange: A1, A2, A3, A4
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3");
        var a4 = CreateSeat(1, 4, "A4");
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4 };

        // Act: User selects A1, A2 -> leaves A3, A4 (2 seats together)
        var act = () => OrphanSeatValidator.Validate(seats, [a1.Id, a2.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSelectionTakesAllRemainingSeatsInRow_ShouldSucceed()
    {
        // Arrange: A1, A2, A3
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3");
        var seats = new List<ShowTimeSeat> { a1, a2, a3 };

        // Act: User selects all 3 seats -> 0 seats left
        var act = () => OrphanSeatValidator.Validate(seats, [a1.Id, a2.Id, a3.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenRowHasAisleAndRemainingClusterHasTwoSeats_ShouldSucceed()
    {
        // Arrange: A1(1), A2(2), [aisle at 3], A3(4), A4(5), A5(6)
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 4, "A3"); // col 4 (aisle between 2 and 4)
        var a4 = CreateSeat(1, 5, "A4");
        var a5 = CreateSeat(1, 6, "A5");
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4, a5 };

        // Act: User selects A1, A2 across the aisle -> A3, A4, A5 remain (3 seats together)
        var act = () => OrphanSeatValidator.Validate(seats, [a1.Id, a2.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenOrphanSeatWasAlreadyPresentBeforeSelection_ShouldNotThrow()
    {
        // Arrange: Row 1 already has A1 (Sold), A2 (Available), A3 (Sold) -> A2 was already an orphan
        var a1 = CreateSeat(1, 1, "A1", status: ShowTimeSeatStatus.Sold);
        var a2 = CreateSeat(1, 2, "A2", status: ShowTimeSeatStatus.Available);
        var a3 = CreateSeat(1, 3, "A3", status: ShowTimeSeatStatus.Sold);

        // Row 2 has B1, B2, B3, B4
        var b1 = CreateSeat(2, 1, "B1");
        var b2 = CreateSeat(2, 2, "B2");
        var b3 = CreateSeat(2, 3, "B3");
        var b4 = CreateSeat(2, 4, "B4");

        var seats = new List<ShowTimeSeat> { a1, a2, a3, b1, b2, b3, b4 };

        // Act: User selects B1, B2 in Row 2. They did NOT create the orphan at A2.
        var act = () => OrphanSeatValidator.Validate(seats, [b1.Id, b2.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenUserSelectsTheOrphanSeatItself_ShouldSucceed()
    {
        // Arrange: A1 (Sold), A2 (Available), A3 (Sold)
        var a1 = CreateSeat(1, 1, "A1", status: ShowTimeSeatStatus.Sold);
        var a2 = CreateSeat(1, 2, "A2", status: ShowTimeSeatStatus.Available);
        var a3 = CreateSeat(1, 3, "A3", status: ShowTimeSeatStatus.Sold);
        var seats = new List<ShowTimeSeat> { a1, a2, a3 };

        // Act: User purchases the lonely A2 seat
        var act = () => OrphanSeatValidator.Validate(seats, [a2.Id]);

        // Assert: Buying the orphan seat resolves it!
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSweetBoxRemainsAlone_ShouldNotBeConsideredOrphanSeat()
    {
        // Arrange: Row has SweetBox B1-B2 (col 1, colSpan 2) and B3, B4 (col 3, 4, colSpan 1)
        var sweetBox = CreateSeat(1, 1, "B1-B2", seatType: SeatType.SweetBox, colSpan: 2);
        var b3 = CreateSeat(1, 3, "B3");
        var b4 = CreateSeat(1, 4, "B4");
        var seats = new List<ShowTimeSeat> { sweetBox, b3, b4 };

        // Act: User selects B3, B4 -> leaves SweetBox B1-B2 (total span = 2)
        var act = () => OrphanSeatValidator.Validate(seats, [b3.Id, b4.Id]);

        // Assert: SweetBox is a 2-seat couple unit, not an orphan seat
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSelectedSeatsWereAlreadyLocked_AndOnlyOneSeatRemainsAtRowStart_ShouldSucceed()
    {
        // Arrange: Row 1 has A1(1), A2(2), A3(3), A4(4)
        // A2, A3, A4 were locked by user during interactive UI selection
        var a1 = CreateSeat(1, 1, "A1", status: ShowTimeSeatStatus.Available);
        var a2 = CreateSeat(1, 2, "A2", status: ShowTimeSeatStatus.Locked);
        var a3 = CreateSeat(1, 3, "A3", status: ShowTimeSeatStatus.Locked);
        var a4 = CreateSeat(1, 4, "A4", status: ShowTimeSeatStatus.Locked);
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4 };

        // Act: User selects A2, A3, A4 -> leaves A1 alone at left edge
        var act = () => OrphanSeatValidator.Validate(seats, [a2.Id, a3.Id, a4.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSelectedSeatsWereAlreadyLocked_AndOnlyOneSeatRemainsAtRowEnd_ShouldSucceed()
    {
        // Arrange: Row 1 has A1(1), A2(2), A3(3), A4(4)
        // A1, A2, A3 were locked by user during interactive UI selection
        var a1 = CreateSeat(1, 1, "A1", status: ShowTimeSeatStatus.Locked);
        var a2 = CreateSeat(1, 2, "A2", status: ShowTimeSeatStatus.Locked);
        var a3 = CreateSeat(1, 3, "A3", status: ShowTimeSeatStatus.Locked);
        var a4 = CreateSeat(1, 4, "A4", status: ShowTimeSeatStatus.Available);
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4 };

        // Act: User selects A1, A2, A3 -> leaves A4 alone at right edge
        var act = () => OrphanSeatValidator.Validate(seats, [a1.Id, a2.Id, a3.Id]);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSelectedSeatIsAlreadySold_ShouldNotTreatItAsAvailableBeforeSelection()
    {
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2", status: ShowTimeSeatStatus.Sold);
        var a3 = CreateSeat(1, 3, "A3");
        var seats = new List<ShowTimeSeat> { a1, a2, a3 };

        var act = () => OrphanSeatValidator.Validate(seats, [a2.Id]);

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSelectionCreatesAnOrphanAndAnotherPairRemains_ShouldThrowDomainException()
    {
        var seats = Enumerable.Range(1, 7)
            .Select(column => CreateSeat(
                1,
                column,
                $"A{column}",
                status: column is >= 3 and <= 5
                    ? ShowTimeSeatStatus.Locked
                    : ShowTimeSeatStatus.Available))
            .ToList();
        var previouslySelectedIds = seats
            .Where(seat => seat.Column is >= 3 and <= 5)
            .Select(seat => seat.Id)
            .ToList();

        foreach (var targetColumn in new[] { 1, 2, 6, 7 })
        {
            var selectedSeatIds = previouslySelectedIds
                .Append(seats.Single(seat => seat.Column == targetColumn).Id);
            var act = () => OrphanSeatValidator.Validate(seats, selectedSeatIds);

            act.Should().Throw<DomainException>(
                $"A{targetColumn} must not leave a newly isolated seat merely because another pair remains");
        }
    }

    [Fact]
    public void Validate_WhenSelectionLeavesOnlyTwoSeparateOrphans_ShouldThrowDomainException()
    {
        var seats = Enumerable.Range(1, 7)
            .Select(column => CreateSeat(
                1,
                column,
                $"A{column}",
                status: column is >= 3 and <= 5
                    ? ShowTimeSeatStatus.Locked
                    : ShowTimeSeatStatus.Available))
            .ToList();
        var selectedSeatIds = seats
            .Where(seat => seat.Column is >= 3 and <= 5 or 1 or 6)
            .Select(seat => seat.Id);

        var act = () => OrphanSeatValidator.Validate(seats, selectedSeatIds);

        act.Should().Throw<DomainException>()
            .WithMessage("*leaves an isolated single seat*");
    }

    [Fact]
    public void Validate_WhenSelectionCreatesOrphanWhileAnExistingOrphanRemains_ShouldSucceed()
    {
        var a1 = CreateSeat(1, 1, "A1", status: ShowTimeSeatStatus.Sold);
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3", status: ShowTimeSeatStatus.Locked);
        var a4 = CreateSeat(1, 4, "A4", status: ShowTimeSeatStatus.Sold);
        var a5 = CreateSeat(1, 5, "A5");
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4, a5 };

        var act = () => OrphanSeatValidator.Validate(seats, [a3.Id]);

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSeatsA2AndA4AreUnavailable_ShouldAllowSelectingA5OrA6()
    {
        var a1 = CreateSeat(1, 1, "A1");
        var a2 = CreateSeat(1, 2, "A2", status: ShowTimeSeatStatus.Locked);
        var a3 = CreateSeat(1, 3, "A3");
        var a4 = CreateSeat(1, 4, "A4", status: ShowTimeSeatStatus.Locked);
        var a5 = CreateSeat(1, 5, "A5");
        var a6 = CreateSeat(1, 6, "A6");
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4, a5, a6 };

        var selectA5 = () => OrphanSeatValidator.Validate(seats, [a5.Id]);
        var selectA6 = () => OrphanSeatValidator.Validate(seats, [a6.Id]);

        selectA5.Should().NotThrow();
        selectA6.Should().NotThrow();
    }

    [Fact]
    public void Validate_WhenSelectingA3WouldStrandA2_ShouldThrowEvenIfA4ToA6RemainTogether()
    {
        var a1 = CreateSeat(1, 1, "A1", status: ShowTimeSeatStatus.Locked);
        var a2 = CreateSeat(1, 2, "A2");
        var a3 = CreateSeat(1, 3, "A3");
        var a4 = CreateSeat(1, 4, "A4");
        var a5 = CreateSeat(1, 5, "A5");
        var a6 = CreateSeat(1, 6, "A6");
        var seats = new List<ShowTimeSeat> { a1, a2, a3, a4, a5, a6 };

        var act = () => OrphanSeatValidator.Validate(seats, [a3.Id]);

        act.Should().Throw<DomainException>()
            .WithMessage("*leaves an isolated single seat at 'A2'*");
    }
}
