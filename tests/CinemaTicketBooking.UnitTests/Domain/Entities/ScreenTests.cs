using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class ScreenTests
{
    private readonly Guid _cinemaId = Guid.NewGuid();

    [Fact]
    public void Create_WithValidSeatMap_ShouldParseDimensionsAndGenerateSeats()
    {
        // Arrange
        // 2 rows, 3 columns:
        // Row 1: Regular, VIP, Empty
        // Row 2: SweetBox, SweetBoxGap, Regular
        var seatMap = "[[1,2,0],[3,4,1]]";

        // Act
        var screen = Screen.Create(_cinemaId, "SCREEN-01", seatMap, ScreenType.TwoD);

        // Assert
        screen.Should().NotBeNull();
        screen.Code.Should().Be("SCREEN-01");
        screen.CinemaId.Should().Be(_cinemaId);
        screen.Type.Should().Be(ScreenType.TwoD);
        screen.RowCount.Should().Be(2);
        screen.ColumnCount.Should().Be(3);
        screen.IsActive.Should().BeTrue();

        // Total seats: (1+1 in row 1) + (1 SweetBox + 1 Regular in row 2) = 4 seats
        screen.TotalSeats.Should().Be(4);
        screen.Seats.Should().HaveCount(4);

        // Verify SweetBox seat code & colspan
        var sweetBox = screen.Seats.First(s => s.Type == SeatType.SweetBox);
        sweetBox.SeatCode.Should().Be("B1-B2");
        sweetBox.Row.Should().Be(2);
        sweetBox.Column.Should().Be(1);
        sweetBox.ColSpan.Should().Be(2);

        // Verify Regular seat codes
        var regularA1 = screen.Seats.First(s => s.SeatCode == "A1");
        regularA1.Row.Should().Be(1);
        regularA1.Column.Should().Be(1);
        regularA1.ColSpan.Should().Be(1);
        regularA1.Type.Should().Be(SeatType.Regular);
    }

    [Fact]
    public void Create_WhenCinemaIdIsEmpty_ShouldThrowDomainException()
    {
        // Act
        var act = () => Screen.Create(Guid.Empty, "SCR-1", "[[1]]", ScreenType.TwoD);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Cinema ID is required.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WhenCodeIsEmptyOrWhitespace_ShouldThrowDomainException(string? code)
    {
        // Act
        var act = () => Screen.Create(_cinemaId, code!, "[[1]]", ScreenType.TwoD);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Screen code cannot be empty.");
    }

    [Fact]
    public void Create_WhenSeatMapIsInvalidJson_ShouldThrowDomainException()
    {
        // Act
        var act = () => Screen.Create(_cinemaId, "SCR-1", "invalid json", ScreenType.TwoD);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Seat map must be a valid JSON array.");
    }

    [Fact]
    public void Create_WhenSeatMapRowsHaveMismatchedColumns_ShouldThrowDomainException()
    {
        // Row 1 has 3 cols, Row 2 has 2 cols
        var seatMap = "[[1,1,1],[1,1]]";

        // Act
        var act = () => Screen.Create(_cinemaId, "SCR-1", seatMap, ScreenType.TwoD);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Row 2 has different column count.");
    }

    [Fact]
    public void Create_WhenSweetBoxNotFollowedByGap_ShouldThrowDomainException()
    {
        // Row 1 has SweetBox (3) followed by Regular (1) instead of SweetBoxGap (4)
        var seatMap = "[[3,1]]";

        // Act
        var act = () => Screen.Create(_cinemaId, "SCR-1", seatMap, ScreenType.TwoD);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*SweetBox at row 1, column 1 must be followed by SweetBoxGap.*");
    }

    [Fact]
    public void Create_WhenSweetBoxAtEndOfRowWithoutRoomForGap_ShouldThrowDomainException()
    {
        // SweetBox at col 2 in a 2-col row
        var seatMap = "[[1,3]]";

        // Act
        var act = () => Screen.Create(_cinemaId, "SCR-1", seatMap, ScreenType.TwoD);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*SweetBox at row 1, column 2 must be followed by SweetBoxGap.*");
    }

    [Fact]
    public void Create_WhenSweetBoxGapWithoutPrecedingSweetBox_ShouldThrowDomainException()
    {
        // Gap (4) at col 1 without preceding SweetBox (3)
        var seatMap = "[[4,1]]";

        // Act
        var act = () => Screen.Create(_cinemaId, "SCR-1", seatMap, ScreenType.TwoD);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*SweetBoxGap at row 1, column 1 must follow SweetBox.*");
    }

    [Fact]
    public void Create_WhenSeatMapHasNoSeatsOnlyEmptyCells_ShouldThrowDomainException()
    {
        // All empty cells
        var seatMap = "[[0,0],[0,0]]";

        // Act
        var act = () => Screen.Create(_cinemaId, "SCR-1", seatMap, ScreenType.TwoD);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Seat map must contain at least one seat.");
    }

    [Fact]
    public void Update_WhenSeatMapChanged_ShouldRegenerateSeats()
    {
        // Arrange
        var screen = Screen.Create(_cinemaId, "SCR-1", "[[1,1]]", ScreenType.TwoD);
        screen.TotalSeats.Should().Be(2);

        // Act - Update to 3 seats in IMAX
        screen.Update("SCR-1-MODIFIED", ScreenType.IMAX, "[[1,1,1]]");

        // Assert
        screen.Code.Should().Be("SCR-1-MODIFIED");
        screen.Type.Should().Be(ScreenType.IMAX);
        screen.TotalSeats.Should().Be(3);
        screen.Seats.Should().HaveCount(3);
    }

    [Fact]
    public void ActivateAndDeactivate_ShouldToggleIsActive()
    {
        // Arrange
        var screen = Screen.Create(_cinemaId, "SCR-1", "[[1]]", ScreenType.TwoD);
        screen.IsActive.Should().BeTrue();

        // Act & Assert
        screen.Deactivate();
        screen.IsActive.Should().BeFalse();

        screen.Activate();
        screen.IsActive.Should().BeTrue();
    }

    [Fact]
    public void DeactivateSeat_ShouldSetSeatInactive()
    {
        // Arrange
        var screen = Screen.Create(_cinemaId, "SCR-1", "[[1]]", ScreenType.TwoD);
        var seat = screen.Seats.First();
        seat.IsActive.Should().BeTrue();

        // Act
        screen.DeactivateSeat(seat.Id);

        // Assert
        seat.IsActive.Should().BeFalse();
    }

    [Fact]
    public void DeactivateSeat_WhenSeatNotFound_ShouldThrowDomainException()
    {
        // Arrange
        var screen = Screen.Create(_cinemaId, "SCR-1", "[[1]]", ScreenType.TwoD);
        var randomId = Guid.NewGuid();

        // Act
        var act = () => screen.DeactivateSeat(randomId);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"Seat with ID '{randomId}' not found.");
    }

    [Fact]
    public void Update_WhenSeatMapIsInvalid_ShouldNotPartiallyChangeScreen()
    {
        var screen = Screen.Create(_cinemaId, "SCR-1", "[[1,1]]", ScreenType.TwoD);
        var originalSeatMap = screen.SeatMap;
        var originalCode = screen.Code;
        var originalType = screen.Type;

        var act = () => screen.Update("SCR-UPDATED", ScreenType.IMAX, "invalid");

        act.Should().Throw<DomainException>();
        screen.SeatMap.Should().Be(originalSeatMap);
        screen.Code.Should().Be(originalCode);
        screen.Type.Should().Be(originalType);
        screen.TotalSeats.Should().Be(2);
    }
}
