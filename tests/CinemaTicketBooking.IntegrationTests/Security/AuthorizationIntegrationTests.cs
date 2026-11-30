using System.Net;
using System.Net.Http.Json;
using CinemaTicketBooking.Application.Abstractions.Identity;
using CinemaTicketBooking.Application.Common.Constants;
using CinemaTicketBooking.Application.Features.Bookings.Dtos;
using CinemaTicketBooking.Application.Features.ShowTimes.Dtos;
using CinemaTicketBooking.IntegrationTests.Common;

namespace CinemaTicketBooking.IntegrationTests.Security;

public class AuthorizationIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthorizationIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateBooking_WithoutAuthorizationHeader_ShouldReturn401Unauthorized()
    {
        // Arrange
        var client = _factory.CreateClient(); // Unauthenticated client
        var dto = new CreateBookingDto(
            ShowTimeId: Guid.NewGuid(),
            SelectedSeatIds: [Guid.NewGuid()],
            Concessions: [],
            PaymentMethod: "VnPay");

        // Act
        var response = await client.PostAsJsonAsync("/api/bookings", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task PaymentResult_WithoutAuthorizationHeader_ShouldReturn401Unauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync(
            "/api/payments/result?txnRef=" + Guid.NewGuid().ToString("N"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminCancelBooking_WhenUserLacksManagePermission_ShouldReturn403Forbidden()
    {
        var client = _factory.CreateClientWithAuth(
            Guid.NewGuid(),
            "customer@example.com",
            roles: ["Customer"],
            permissions: []);

        var response = await client.PutAsync(
            $"/api/admin/bookings/{Guid.NewGuid()}/cancel",
            content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminShowTimeEndpoint_WhenUserLacksManagePermission_ShouldReturn403Forbidden()
    {
        // Arrange: User with Customer role and NO admin permission
        var userId = Guid.NewGuid();
        var client = _factory.CreateClientWithAuth(userId, "customer@example.com", roles: ["Customer"], permissions: []);

        var dto = new CreateShowTimeDto(
            MovieId: Guid.NewGuid(),
            ScreenId: Guid.NewGuid(),
            StartAt: DateTimeOffset.UtcNow.AddDays(2));

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/showtimes", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminCalendarEndpoint_WhenUserHasViewPermission_ShouldReturnOk()
    {
        // Arrange: User with ShowTimesView permission only
        var adminId = Guid.NewGuid();
        var client = _factory.CreateClientWithAuth(
            adminId,
            "admin@example.com",
            roles: ["Admin"],
            permissions: [PermissionNames.ShowTimesView]);

        // Act
        var response = await client.GetAsync("/api/admin/showtimes/calendar?cinemaId=" + Guid.NewGuid() + "&date=" + DateTime.UtcNow.ToString("yyyy-MM-dd"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminCalendarEndpoint_WhenUserHasManageButNotViewPermission_ShouldReturn403Forbidden()
    {
        var client = _factory.CreateClientWithAuth(
            Guid.NewGuid(),
            "admin@example.com",
            roles: ["Admin"],
            permissions: [PermissionNames.ShowTimesManage]);

        var response = await client.GetAsync(
            "/api/admin/showtimes/calendar?cinemaId=" +
            Guid.NewGuid() +
            "&date=" +
            DateTime.UtcNow.ToString("yyyy-MM-dd"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminRolesDropdown_WhenUserHasViewPermission_ShouldReturnAllRoles()
    {
        var client = _factory.CreateClientWithAuth(
            Guid.NewGuid(),
            "admin@example.com",
            roles: ["Admin"],
            permissions: [PermissionNames.UserSystemView]);

        var response = await client.GetAsync("/api/admin/roles/dropdown");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var roles = await response.Content.ReadFromJsonAsync<List<RoleDropdownDto>>();
        roles.Should().NotBeNullOrEmpty();
        roles!.Should().Contain(x => x.Name == "Admin");
        roles.Should().Contain(x => x.Name == "Customer");
    }

    [Fact]
    public async Task AdminRolesDropdown_WhenUserLacksViewPermission_ShouldReturn403Forbidden()
    {
        var client = _factory.CreateClientWithAuth(
            Guid.NewGuid(),
            "customer@example.com",
            roles: ["Customer"],
            permissions: []);

        var response = await client.GetAsync("/api/admin/roles/dropdown");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ValidateSeatSelection_WithoutAuthorizationHeader_ShouldReturn401Unauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            $"/api/showtimes/{Guid.NewGuid()}/seats/validate-selection",
            Array.Empty<Guid>());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task FileUpload_WhenUserLacksFilesManagePermission_ShouldReturn403Forbidden()
    {
        var client = _factory.CreateClientWithAuth(
            Guid.NewGuid(),
            "customer@example.com",
            roles: ["Customer"],
            permissions: []);
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([]), "file", "image.png");

        var response = await client.PostAsync("/api/files/upload", content);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
