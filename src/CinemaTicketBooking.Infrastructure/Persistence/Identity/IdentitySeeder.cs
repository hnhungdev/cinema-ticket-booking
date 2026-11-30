using CinemaTicketBooking.Application.Common.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CinemaTicketBooking.Infrastructure.Persistence.Identity;

public static class IdentitySeeder
{
    public const string DemoUserEmail = "customer@cinema.local";
    public const string DemoUserPassword = "Customer123!";

    public const string AdminUserEmail = "admin@cinema.local";
    public const string AdminUserPassword = "Admin123!";

    private static readonly SemaphoreSlim _semaphore = new(1, 1);

    public static async Task SeedAsync(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        await _semaphore.WaitAsync();
        try
        {
            await SeedRolesAsync(roleManager);
            await SeedRoleClaimsAsync(roleManager);

            await EnsureUserAsync(
                userManager,
                AdminUserEmail,
                AdminUserPassword,
                "Site Admin",
                RoleNames.Admin);

            await EnsureUserAsync(
                userManager,
                DemoUserEmail,
                DemoUserPassword,
                "Demo User",
                RoleNames.Customer);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private static async Task SeedRolesAsync(
        RoleManager<ApplicationRole> roleManager)
    {
        foreach (var (name, displayName) in RoleSeeder.All)
        {
            var role = await roleManager.FindByNameAsync(name);

            if (role is null)
            {
                var result = await roleManager.CreateAsync(
                    new ApplicationRole
                    {
                        Name = name,
                        DisplayName = displayName
                    });

                if (!result.Succeeded && result.Errors.All(e => e.Code == "DuplicateRoleName"))
                {
                    continue;
                }

                EnsureSuccess(result);
            }
            else if (role.DisplayName != displayName)
            {
                role.DisplayName = displayName;

                var result = await roleManager.UpdateAsync(role);

                EnsureSuccess(result);
            }
        }
    }

    private static async Task SeedRoleClaimsAsync(
        RoleManager<ApplicationRole> roleManager)
    {
        foreach (var (roleName, permissionNames)
                 in RolePermissionSeeder.Permissions)
        {
            var role = await roleManager.FindByNameAsync(roleName);

            if (role is null)
                continue;

            var existingClaims =
                await roleManager.GetClaimsAsync(role);

            var existingPermissions = existingClaims
                .Where(x => x.Type == PermissionNames.ClaimType)
                .Select(x => x.Value)
                .ToHashSet();

            foreach (var permission in permissionNames)
            {
                if (existingPermissions.Contains(permission))
                    continue;

                var result = await roleManager.AddClaimAsync(
                    role,
                    new Claim(
                        PermissionNames.ClaimType,
                        permission));

                if (!result.Succeeded && result.Errors.Any(e => e.Description.Contains("concurrency failure")))
                {
                    continue;
                }

                EnsureSuccess(result);
            }
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName
            };

            var createResult =
                await userManager.CreateAsync(user, password);

            EnsureSuccess(createResult);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var result =
                await userManager.AddToRoleAsync(user, role);

            EnsureSuccess(result);
        }
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var errors = string.Join(
            "; ",
            result.Errors.Select(x => x.Description));

        throw new InvalidOperationException(
            $"Identity seeding failed: {errors}");
    }
}

public static class RoleSeeder
{
    public static readonly Dictionary<string, string> All = new()
    {
        [RoleNames.Admin] = "Quản trị hệ thống",
        [RoleNames.Manager] = "Quản trị rạp",
        [RoleNames.TicketStaff] = "Quản trị bán vé",
        [RoleNames.Customer] = "Khách hàng"
    };
}

public static class PermissionSeeder
{
    public static readonly Dictionary<string, string> All = new()
    {
        [PermissionNames.BookingsView] =
            "Xem đơn đặt vé",

        [PermissionNames.BookingsManage] =
            "Bán vé & Kiểm tra đơn vé",

        [PermissionNames.CinemasView] =
            "Xem danh sách rạp",

        [PermissionNames.CinemasManage] =
            "Quản lý rạp chiếu",

        [PermissionNames.ScreensView] =
            "Xem phòng chiếu",

        [PermissionNames.ScreensManage] =
            "Quản lý phòng chiếu",

        [PermissionNames.MoviesView] =
            "Xem danh sách phim",

        [PermissionNames.MoviesManage] =
            "Quản lý kho phim",

        [PermissionNames.ShowTimesView] =
            "Xem lịch chiếu",

        [PermissionNames.ShowTimesManage] =
            "Quản lý lịch chiếu",

        [PermissionNames.PricingPoliciesView] =
            "Xem chính sách giá",

        [PermissionNames.PricingPoliciesManage] =
            "Quản lý chính sách giá",

        [PermissionNames.ConcessionsView] =
            "Xem danh mục bắp nước",

        [PermissionNames.ConcessionsManage] =
            "Quản lý bắp nước",

        [PermissionNames.CustomersView] =
            "Xem danh sách khách hàng",

        [PermissionNames.CustomersManage] =
            "Quản lý hồ sơ khách hàng",

        [PermissionNames.UserSystemView] =
            "Xem danh sách tài khoản hệ thống",

        [PermissionNames.UserSystemManage] =
            "Quản lý tài khoản hệ thống",

        [PermissionNames.FilesManage] =
            "Tải ảnh lên hệ thống",

        [PermissionNames.DashboardView] =
            "Xem bảng điều khiển"
    };
}

public static class RolePermissionSeeder
{
    public static readonly Dictionary<string, string[]> Permissions = new()
    {
        [RoleNames.Admin] =
            PermissionSeeder.All.Keys.ToArray(),

        [RoleNames.Manager] =
        [
            PermissionNames.BookingsView,
            PermissionNames.BookingsManage,

            PermissionNames.CinemasView,

            PermissionNames.ScreensView,
            PermissionNames.ScreensManage,

            PermissionNames.MoviesView,
            PermissionNames.MoviesManage,

            PermissionNames.ShowTimesView,
            PermissionNames.ShowTimesManage,

            PermissionNames.PricingPoliciesView,
            PermissionNames.PricingPoliciesManage,

            PermissionNames.ConcessionsView,
            PermissionNames.ConcessionsManage,

            PermissionNames.CustomersView,

            PermissionNames.FilesManage,

            PermissionNames.DashboardView
        ],

        [RoleNames.TicketStaff] =
        [
            PermissionNames.BookingsView,
            PermissionNames.BookingsManage,

            PermissionNames.MoviesView,
            PermissionNames.ShowTimesView,

            PermissionNames.ConcessionsView,

            PermissionNames.CustomersView,

            PermissionNames.DashboardView
        ],

        [RoleNames.Customer] = []
    };
}