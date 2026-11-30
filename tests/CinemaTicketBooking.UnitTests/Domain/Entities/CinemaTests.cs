using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class CinemaTests
{
    [Fact]
    public void Create_WithValidParameters_ShouldCreateCinema()
    {
        // Act
        var cinema = Cinema.Create(
            "CGV Vincom Center",
            "https://example.com/cgv.jpg",
            "72 Le Thanh Ton, District 1, HCMC");

        // Assert
        cinema.Should().NotBeNull();
        cinema.Name.Should().Be("CGV Vincom Center");
        cinema.ImageUrl.Should().Be("https://example.com/cgv.jpg");
        cinema.Address.Should().Be("72 Le Thanh Ton, District 1, HCMC");
        cinema.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData("", "https://example.com/img.jpg", "Address", "Cinema name is required.")]
    [InlineData("Name", "", "Address", "Cinema image URL is required.")]
    [InlineData("Name", "https://example.com/img.jpg", "", "Cinema address is required.")]
    public void Create_WhenParametersInvalid_ShouldThrowDomainException(
        string name, string imageUrl, string address, string expectedError)
    {
        // Act
        var act = () => Cinema.Create(name, imageUrl, address);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage(expectedError);
    }

    [Fact]
    public void ActivateAndDeactivate_ShouldToggleIsActive()
    {
        // Arrange
        var cinema = Cinema.Create("Beta Cinema", "https://example.com/beta.jpg", "123 Street");
        cinema.IsActive.Should().BeTrue();

        // Act & Assert
        cinema.Deactivate();
        cinema.IsActive.Should().BeFalse();

        cinema.Activate();
        cinema.IsActive.Should().BeTrue();
    }
}
