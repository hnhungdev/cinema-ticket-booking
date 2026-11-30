using System.Net;
using System.Net.Http.Json;
using CinemaTicketBooking.Application.Common.Constants;
using CinemaTicketBooking.IntegrationTests.Common;
using CinemaTicketBooking.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CinemaTicketBooking.IntegrationTests.Security;

public class UserEndpointIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public UserEndpointIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetPagedUsers_WithRoleAndStatusFilters_AppliesFiltersBeforePaging()
    {
        var marker = $"user-filter-{Guid.NewGuid():N}";
        var lockedCustomer = await CreateUserAsync(
            $"{marker}-locked-customer@example.com",
            "Customer",
            isLocked: true);
        await CreateUserAsync(
            $"{marker}-active-customer@example.com",
            "Customer",
            isLocked: false);
        await CreateUserAsync(
            $"{marker}-locked-admin@example.com",
            "Admin",
            isLocked: true);

        using var client = _factory.CreateClientWithAuth(
            Guid.NewGuid(),
            "admin@example.com",
            roles: ["Admin"],
            permissions: [PermissionNames.UserSystemView]);

        var lockedResponse = await client.GetAsync(
            $"/api/admin/users?pageNumber=1&pageSize=1&searchTerm={marker}&role=Customer&status=locked");
        lockedResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var lockedResult = await lockedResponse.Content
            .ReadFromJsonAsync<PagedUsersResponse>();
        lockedResult.Should().NotBeNull();
        lockedResult!.TotalItems.Should().Be(1);
        lockedResult.Items.Should().ContainSingle(user =>
            user.Id == lockedCustomer.Id &&
            user.Role == "Customer" &&
            user.IsLockedOut);

        var activeResponse = await client.GetAsync(
            $"/api/admin/users?pageNumber=1&pageSize=1&searchTerm={marker}&role=Customer&status=active");
        activeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var activeResult = await activeResponse.Content
            .ReadFromJsonAsync<PagedUsersResponse>();
        activeResult.Should().NotBeNull();
        activeResult!.TotalItems.Should().Be(1);
        activeResult.Items.Should().ContainSingle(user =>
            user.Email == $"{marker}-active-customer@example.com" &&
            user.Role == "Customer" &&
            !user.IsLockedOut);
    }

    private async Task<ApplicationUser> CreateUserAsync(
        string email,
        string roleName,
        bool isLocked)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<ApplicationRole>>();

        var role = await roleManager.FindByNameAsync(roleName);
        role.Should().NotBeNull();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = email
        };

        var createResult = await userManager.CreateAsync(user, "Test-password-123!");
        createResult.Succeeded.Should().BeTrue(
            string.Join("; ", createResult.Errors.Select(error => error.Description)));

        var addRoleResult = await userManager.AddToRoleAsync(user, roleName);
        addRoleResult.Succeeded.Should().BeTrue(
            string.Join("; ", addRoleResult.Errors.Select(error => error.Description)));

        if (isLocked)
        {
            var enableLockoutResult = await userManager.SetLockoutEnabledAsync(user, true);
            enableLockoutResult.Succeeded.Should().BeTrue();

            var lockResult = await userManager.SetLockoutEndDateAsync(
                user,
                DateTimeOffset.UtcNow.AddDays(1));
            lockResult.Succeeded.Should().BeTrue();
        }

        return user;
    }

    private sealed record PagedUsersResponse(
        IReadOnlyList<UserResponse> Items,
        int TotalItems);

    private sealed record UserResponse(
        Guid Id,
        string Email,
        bool IsLockedOut,
        string Role);
}
