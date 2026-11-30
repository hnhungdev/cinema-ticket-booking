using CinemaTicketBooking.Application.Abstractions;
using CinemaTicketBooking.Application.Abstractions.Repositories;
using CinemaTicketBooking.Application.Common.Exceptions;
using CinemaTicketBooking.Application.Features.ShowTimes.Queries;
using CinemaTicketBooking.UnitTests.Common;
using Moq;

namespace CinemaTicketBooking.UnitTests.Application.Queries;

public class ValidateSeatSelectionQueryTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IShowTimeRepository> _showTimeRepoMock = new();

    public ValidateSeatSelectionQueryTests()
    {
        _uowMock.Setup(u => u.ShowTimes).Returns(_showTimeRepoMock.Object);
    }

    [Fact]
    public async Task Handle_WhenSeatListIsEmpty_ShouldReturnInvalid()
    {
        // Arrange
        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var query = new ValidateSeatSelectionQuery(Guid.NewGuid(), [], _userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Message.Should().Be("Select at least one seat.");
    }

    [Fact]
    public async Task Handle_WhenMoreThanEightSeats_ShouldReturnInvalid()
    {
        // Arrange
        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var seatIds = Enumerable.Range(1, 9).Select(_ => Guid.NewGuid()).ToList();
        var query = new ValidateSeatSelectionQuery(Guid.NewGuid(), seatIds, _userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Message.Should().Be("You can select up to 8 seats per booking.");
    }

    [Fact]
    public async Task Handle_WhenShowTimeNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        var showTimeId = Guid.NewGuid();
        _showTimeRepoMock.Setup(r => r.GetByIdWithAllSeatsAsync(showTimeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CinemaTicketBooking.Domain.Entities.ShowTime?)null);

        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var query = new ValidateSeatSelectionQuery(showTimeId, [Guid.NewGuid()], _userId);

        // Act
        var act = () => handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"*{showTimeId}*");
    }

    [Fact]
    public async Task Handle_WhenSeatDoesNotExistInShowTime_ShouldReturnInvalid()
    {
        // Arrange
        var screen = TestDataFactory.CreateScreen(seatMap: "[[1,1,1,1]]");
        var showTime = TestDataFactory.CreateShowTime(screen: screen);

        _showTimeRepoMock.Setup(r => r.GetByIdWithAllSeatsAsync(showTime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(showTime);

        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var nonExistentSeatId = Guid.NewGuid();
        var query = new ValidateSeatSelectionQuery(showTime.Id, [nonExistentSeatId], _userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Message.Should().Contain("do not belong to this showtime");
    }

    [Fact]
    public async Task Handle_WhenContiguousRuleFails_ShouldReturnInvalid()
    {
        // Arrange: 4-seat row: A1, A2, A3, A4. User selects A1 and A3 (skipping A2)
        var screen = TestDataFactory.CreateScreen(seatMap: "[[1,1,1,1]]");
        var showTime = TestDataFactory.CreateShowTime(screen: screen);

        _showTimeRepoMock.Setup(r => r.GetByIdWithAllSeatsAsync(showTime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(showTime);

        var seats = showTime.Seats.OrderBy(s => s.Column).ToList();
        var selectedIds = new List<Guid> { seats[0].Id, seats[2].Id };

        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var query = new ValidateSeatSelectionQuery(showTime.Id, selectedIds, _userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Message.Should().Contain("must be contiguous");
        result.Message.Should().Contain("gap between 'A1' and 'A3'");
    }

    [Fact]
    public async Task Handle_WhenOrphanRuleFails_ShouldReturnInvalid()
    {
        // Arrange: 4-seat row: A1, A2, A3, A4. User selects A2 and A3 (leaving A1 and A4 orphan)
        var screen = TestDataFactory.CreateScreen(seatMap: "[[1,1,1,1]]");
        var showTime = TestDataFactory.CreateShowTime(screen: screen);

        _showTimeRepoMock.Setup(r => r.GetByIdWithAllSeatsAsync(showTime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(showTime);

        var seats = showTime.Seats.OrderBy(s => s.Column).ToList();
        var selectedIds = new List<Guid> { seats[1].Id, seats[2].Id };

        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var query = new ValidateSeatSelectionQuery(showTime.Id, selectedIds, _userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Message.Should().Contain("leaves an isolated single seat");
    }

    [Fact]
    public async Task Handle_WhenSelectionIsValid_ShouldReturnValid()
    {
        // Arrange: 4-seat row: A1, A2, A3, A4. User selects all 4 or A1 and A2
        var screen = TestDataFactory.CreateScreen(seatMap: "[[1,1,1,1]]");
        var showTime = TestDataFactory.CreateShowTime(screen: screen);

        _showTimeRepoMock.Setup(r => r.GetByIdWithAllSeatsAsync(showTime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(showTime);

        var seats = showTime.Seats.OrderBy(s => s.Column).ToList();
        var selectedIds = new List<Guid> { seats[0].Id, seats[1].Id };

        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var query = new ValidateSeatSelectionQuery(showTime.Id, selectedIds, _userId);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Message.Should().Be("Seat selection is valid.");
    }

    [Fact]
    public async Task Handle_WhenSeatIsLockedByAnotherUser_ShouldReturnInvalid()
    {
        var screen = TestDataFactory.CreateScreen(seatMap: "[[1,1,1,1]]");
        var showTime = TestDataFactory.CreateShowTime(screen: screen);
        var seat = showTime.Seats.First();
        showTime.LockSeat(
            seat.Id,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddMinutes(5));

        _showTimeRepoMock.Setup(r => r.GetByIdWithAllSeatsAsync(showTime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(showTime);

        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var query = new ValidateSeatSelectionQuery(showTime.Id, [seat.Id], _userId);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Message.Should().Be("One or more selected seats are no longer available.");
    }

    [Fact]
    public async Task Handle_WhenSeatIsLockedByCurrentUser_ShouldReturnValid()
    {
        var screen = TestDataFactory.CreateScreen(seatMap: "[[1,1,1,1]]");
        var showTime = TestDataFactory.CreateShowTime(screen: screen);
        var seat = showTime.Seats.First();
        showTime.LockSeat(
            seat.Id,
            _userId,
            DateTimeOffset.UtcNow.AddMinutes(5));

        _showTimeRepoMock.Setup(r => r.GetByIdWithAllSeatsAsync(showTime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(showTime);

        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var query = new ValidateSeatSelectionQuery(showTime.Id, [seat.Id], _userId);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsValid.Should().BeTrue();
        result.Message.Should().Be("Seat selection is valid.");
    }

    [Fact]
    public async Task Handle_WhenSeatIsReservedForCurrentUsersPendingBooking_ShouldReturnInvalid()
    {
        var screen = TestDataFactory.CreateScreen(seatMap: "[[1,1,1,1]]");
        var showTime = TestDataFactory.CreateShowTime(screen: screen);
        var seat = showTime.Seats.First();
        var now = DateTimeOffset.UtcNow;
        showTime.LockSeat(seat.Id, _userId, now.AddMinutes(5));
        showTime.ExtendSeatLock(
            seat.Id,
            _userId,
            Guid.NewGuid(),
            now,
            now.AddMinutes(10));

        _showTimeRepoMock.Setup(r => r.GetByIdWithAllSeatsAsync(showTime.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(showTime);

        var handler = new ValidateSeatSelectionQueryHandler(_uowMock.Object);
        var query = new ValidateSeatSelectionQuery(showTime.Id, [seat.Id], _userId);

        var result = await handler.Handle(query, CancellationToken.None);

        result.IsValid.Should().BeFalse();
        result.Message.Should().Be("One or more selected seats are no longer available.");
    }
}
