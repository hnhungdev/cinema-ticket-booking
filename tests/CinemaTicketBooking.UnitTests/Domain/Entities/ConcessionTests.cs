using CinemaTicketBooking.Domain.Entities;
using CinemaTicketBooking.Domain.Exceptions;

namespace CinemaTicketBooking.UnitTests.Domain.Entities;

public class ConcessionTests
{
    [Fact]
    public void Create_WithValidParameters_ShouldCreateConcession()
    {
        // Act
        var concession = Concession.Create("Combo 1 Popcorn + 2 Drinks", 120_000m, "https://example.com/combo.jpg");

        // Assert
        concession.Should().NotBeNull();
        concession.Name.Should().Be("Combo 1 Popcorn + 2 Drinks");
        concession.Price.Should().Be(120_000m);
        concession.ImageUrl.Should().Be("https://example.com/combo.jpg");
        concession.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData("", 50_000, "https://example.com/img.jpg", "Concession name is required.")]
    [InlineData("   ", 50_000, "https://example.com/img.jpg", "Concession name is required.")]
    [InlineData("Popcorn", -1, "https://example.com/img.jpg", "Concession price cannot be negative.")]
    [InlineData("Popcorn", 50_000, "", "Concession image URL is required.")]
    [InlineData("Popcorn", 50_000, "   ", "Concession image URL is required.")]
    public void Create_WhenParametersInvalid_ShouldThrowDomainException(
        string name, decimal price, string imageUrl, string expectedError)
    {
        // Act
        var act = () => Concession.Create(name, price, imageUrl);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage(expectedError);
    }

    [Fact]
    public void ActivateAndDeactivate_ShouldToggleIsActive()
    {
        // Arrange
        var concession = Concession.Create("Soda", 30_000m, "https://example.com/soda.jpg");
        concession.IsActive.Should().BeTrue();

        // Act & Assert
        concession.Deactivate();
        concession.IsActive.Should().BeFalse();

        concession.Activate();
        concession.IsActive.Should().BeTrue();
    }
}
