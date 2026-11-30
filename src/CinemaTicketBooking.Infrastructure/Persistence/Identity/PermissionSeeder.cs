using CinemaTicketBooking.Application.Common.Constants;

public static class PermissionSeeder
{
    public static readonly Dictionary<string, string> All = new()
    {
        { PermissionNames.BookingsView, "Xem đơn đặt vé" },
        { PermissionNames.BookingsManage, "Bán vé & Kiểm tra đơn vé" },
        { PermissionNames.CinemasView, "Xem danh sách rạp" },
        { PermissionNames.CinemasManage, "Quản lý rạp chiếu" },
        { PermissionNames.ScreensView, "Xem phòng chiếu" },
        { PermissionNames.ScreensManage, "Quản lý phòng chiếu" },
        { PermissionNames.MoviesView, "Xem danh sách phim" },
        { PermissionNames.MoviesManage, "Quản lý kho phim" },
        { PermissionNames.ShowTimesView, "Xem lịch chiếu" },
        { PermissionNames.ShowTimesManage, "Quản lý lịch chiếu" },
        { PermissionNames.PricingPoliciesView, "Xem chính sách giá" },
        { PermissionNames.PricingPoliciesManage, "Quản lý chính sách giá" },
        { PermissionNames.ConcessionsView, "Xem danh mục bắp nước" },
        { PermissionNames.ConcessionsManage, "Quản lý bắp nước" },
        { PermissionNames.CustomersView, "Xem danh sách khách hàng" },
        { PermissionNames.CustomersManage, "Quản lý hồ sơ khách hàng" },
        { PermissionNames.UserSystemView, "Xem danh sách tài khoản hệ thống" },
        { PermissionNames.UserSystemManage, "Quản lý tài khoản hệ thống" },
        { PermissionNames.FilesManage, "Tải ảnh lên hệ thống" },
        { PermissionNames.DashboardView, "Xem bảng điều khiển" }
    };
}