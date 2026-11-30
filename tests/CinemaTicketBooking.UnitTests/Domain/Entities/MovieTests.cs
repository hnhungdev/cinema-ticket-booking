using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Enums;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class MovieTests
{
    [Fact]
    public void Create_WithValidParameters_ShouldCreateMovie()
    {
        // Arrange
        var release = DateOnly.FromDateTime(DateTime.UtcNow);
        var end = release.AddDays(30);

        // Act
        var movie = Movie.Create(
            "Interstellar",
            "Epic sci-fi adventure",
            "https://example.com/poster.jpg",
            "Paramount",
            "Christopher Nolan",
            "https://youtube.com/trailer",
            169,
            MovieGenre.SciFi,
            release,
            end);

        // Assert
        movie.Should().NotBeNull();
        movie.Name.Should().Be("Interstellar");
        movie.Duration.Should().Be(169);
        movie.Genre.Should().Be(MovieGenre.SciFi);
        movie.ReleaseDate.Should().Be(release);
        movie.EndDate.Should().Be(end);
    }

    [Theory]
    [InlineData("", "desc", "img", "studio", "director", 120, "Movie name cannot be empty.")]
    [InlineData("name", "", "img", "studio", "director", 120, "Movie description cannot be empty.")]
    [InlineData("name", "desc", "", "studio", "director", 120, "Movie thumbnail URL cannot be empty.")]
    [InlineData("name", "desc", "img", "", "director", 120, "Movie studio cannot be empty.")]
    [InlineData("name", "desc", "img", "studio", "", 120, "Movie director cannot be empty.")]
    [InlineData("name", "desc", "img", "studio", "director", 0, "Movie duration must be greater than zero.")]
    [InlineData("name", "desc", "img", "studio", "director", -10, "Movie duration must be greater than zero.")]
    public void Create_WhenRequiredFieldsInvalid_ShouldThrowDomainException(
        string name, string desc, string img, string studio, string director, int duration, string expectedError)
    {
        // Act
        var act = () => Movie.Create(
            name, desc, img, studio, director, null, duration, MovieGenre.Action,
            DateOnly.FromDateTime(DateTime.UtcNow), null);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage(expectedError);
    }

    [Fact]
    public void Create_WhenReleaseDateAfterEndDate_ShouldThrowDomainException()
    {
        // Arrange
        var release = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));
        var end = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)); // End before release

        // Act
        var act = () => Movie.Create(
            "Name", "Desc", "Img", "Studio", "Director", null, 120, MovieGenre.Action, release, end);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Movie end date must be after release date.");
    }

    [Fact]
    public void GetStatus_WhenCurrentDateBeforeRelease_ShouldReturnUpcoming()
    {
        // Arrange
        var release = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));
        var movie = Movie.Create(
            "Avatar 3", "Desc", "Img", "Fox", "James Cameron", null, 180, MovieGenre.Action, release, null);

        // Act
        var status = movie.GetStatus(DateOnly.FromDateTime(DateTime.UtcNow));

        // Assert
        status.Should().Be(MovieStatus.Upcoming);
    }

    [Fact]
    public void GetStatus_WhenCurrentDateWithinReleaseAndEnd_ShouldReturnNowShowing()
    {
        // Arrange
        var release = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5));
        var end = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(20));
        var movie = Movie.Create(
            "Avatar 3", "Desc", "Img", "Fox", "James Cameron", null, 180, MovieGenre.Action, release, end);

        // Act
        var status = movie.GetStatus(DateOnly.FromDateTime(DateTime.UtcNow));

        // Assert
        status.Should().Be(MovieStatus.NowShowing);
    }

    [Fact]
    public void GetStatus_WhenCurrentDateAfterEndDate_ShouldReturnNoShow()
    {
        // Arrange
        var release = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var end = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5));
        var movie = Movie.Create(
            "Avatar 3", "Desc", "Img", "Fox", "James Cameron", null, 180, MovieGenre.Action, release, end);

        // Act
        var status = movie.GetStatus(DateOnly.FromDateTime(DateTime.UtcNow));

        // Assert
        status.Should().Be(MovieStatus.NoShow);
    }

    [Fact]
    public void Create_WhenReleaseDateEqualsEndDate_ShouldBeValid()
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow);

        var act = () => Movie.Create(
            "One Day Movie", "Desc", "Img", "Studio", "Director",
            null, 120, MovieGenre.Action, date, date);

        act.Should().NotThrow();
    }
}
