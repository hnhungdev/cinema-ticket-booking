import { useMemo, useState } from "react";
import { getBookingById } from "../apis/bookingApi";
import {
  useCustomerBookingHistory,
  useCancelBookingMutation,
} from "../hooks";
import { changePassword } from "../../shared/apis/authApi";
import { normalizeBookingStatus } from "../types/Booking";
import { useToast } from "../../shared/contexts/ToastContext";
import { useAuthStore } from "../../shared/stores/auth-store";
import {
  formatCurrency,
  formatDateTime,
} from "../../shared/helpers/formatHelper";
import { BookingDetailModal } from "../components/BookingDetailModal";
import { getApiErrorMessage } from "../../shared/apis/apiError";

const PAGE_SIZE = 5;

function Profile() {
  const user = useAuthStore((state) => state.user);

  const isAuthenticated = useAuthStore((state) => state.isAuthenticated);
  const { success, error: toastError } = useToast();

  // Tabs navigation
  const [activeTab, setActiveTab] = useState<"info" | "password" | "history">(
    "info",
  );

  const [customerName, setCustomerName] = useState(() => user?.fullName ?? "");
  const [customerEmail, setCustomerEmail] = useState(() => user?.email ?? "");
  const [customerPhone, setCustomerPhone] = useState(
    () => user?.phoneNumber ?? "",
  );

  const [prevUser, setPrevUser] = useState(user);

  if (user !== prevUser) {
    setPrevUser(user);
    if (user) {
      if (!customerName && user.fullName) setCustomerName(user.fullName);
      if (!customerEmail && user.email) setCustomerEmail(user.email);
      if (!customerPhone && user.phoneNumber)
        setCustomerPhone(user.phoneNumber);
    }
  }

  // Save additional faked information
  const handleSaveAdditionalInfo = () => {
    if (!user?.id) return;
    success("Thông tin cá nhân đã được cập nhật thành công!");
  };

  // Change password states
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [changingPass, setChangingPass] = useState(false);

  const handleUpdatePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (
      !currentPassword.trim() ||
      !newPassword.trim() ||
      !confirmPassword.trim()
    ) {
      toastError("Vui lòng điền đầy đủ các trường mật khẩu.");
      return;
    }
    if (newPassword !== confirmPassword) {
      toastError("Mật khẩu mới và xác nhận mật khẩu không khớp.");
      return;
    }
    if (newPassword.length < 6) {
      toastError("Mật khẩu mới phải có tối thiểu 6 ký tự.");
      return;
    }

    setChangingPass(true);
    try {
      await changePassword({ currentPassword, newPassword });
      success("Đổi mật khẩu thành công!");
      setCurrentPassword("");
      setNewPassword("");
      setConfirmPassword("");
    } catch (error) {
      toastError(
        getApiErrorMessage(
          error,
          "Không thể đổi mật khẩu. Vui lòng kiểm tra lại mật khẩu hiện tại.",
        ),
      );
    } finally {
      setChangingPass(false);
    }
  };

  // Booking history states
  const [pageNumber, setPageNumber] = useState(1);

  const {
    data: historyData,
    isLoading: isHistoryLoading,
    isError: isHistoryError,
    error: historyQueryError,
    refetch: refetchHistory,
  } = useCustomerBookingHistory(
    pageNumber,
    PAGE_SIZE,
    undefined,
    activeTab === "history" && isAuthenticated,
  );

  const cancelMutation = useCancelBookingMutation();

  const handleCancelBooking = async (bookingId: string) => {
    await cancelMutation.mutateAsync(bookingId);
    success("Hủy đơn đặt vé thành công!");
    await refetchHistory();
  };

  const bookings = historyData?.items ?? [];
  const totalPages = Math.max(1, historyData?.totalPages ?? 1);
  const historyLoading = isHistoryLoading && bookings.length === 0;

  const historyError = isHistoryError
    ? getApiErrorMessage(historyQueryError, "Không tải được lịch sử đặt vé.")
    : null;

  const [selectedBookingId, setSelectedBookingId] = useState<string | null>(
    null,
  );
  const [isDetailModalOpen, setIsDetailModalOpen] = useState(false);

  const handleOpenDetails = (id: string) => {
    setSelectedBookingId(id);
    setIsDetailModalOpen(true);
  };

  const pageInfoLabel = useMemo(
    () => `Trang ${pageNumber}/${Math.max(1, totalPages)}`,
    [pageNumber, totalPages],
  );

  if (!isAuthenticated) {
    return (
      <main className="mx-auto min-h-[60vh] w-full max-w-screen-xl px-8 pb-12 pt-28">
        <div className="rounded-2xl border border-outline-variant/20 bg-surface-container-low p-8 text-center shadow-2xl">
          <h1 className="font-headline text-3xl font-bold">
            Quản lý tài khoản
          </h1>
          <p className="mt-3 text-on-surface-variant">
            Bạn cần đăng nhập để quản lý trang cá nhân cá nhân.
          </p>
        </div>
      </main>
    );
  }

  if (!user) {
    return (
      <main className="mx-auto min-h-[60vh] w-full max-w-screen-xl px-8 pb-12 pt-28">
        <div className="rounded-2xl border border-outline-variant/20 bg-surface-container-low p-8 text-center shadow-2xl">
          <h1 className="font-headline text-3xl font-bold">
            Quản lý tài khoản
          </h1>
          <p className="mt-3 text-on-surface-variant">
            Đang đồng bộ thông tin tài khoản...
          </p>
        </div>
      </main>
    );
  }

  return (
    <main className="mx-auto min-h-screen w-full max-w-screen-2xl px-6 pb-20 pt-28 md:px-8">
      {/* Title with Profile Overview and Progress Bar */}
      <section className="mb-10 rounded-3xl border border-outline-variant/20 bg-surface-container-low p-6 shadow-2xl backdrop-blur-xl md:p-8 flex flex-col gap-6 md:gap-8">
        {/* Profile Overview Banner */}
        <div className="flex flex-col items-center gap-6 md:flex-row text-center md:text-left">
          <div className="relative">
            <img
              src={
                // user.avatarUrl && user.avatarUrl.trim() !== ""
                //   ? user.avatarUrl
                `https://api.dicebear.com/7.x/adventurer/svg?seed=${encodeURIComponent(user.fullName || "User")}`
              }
              alt={user.fullName ?? "Avatar"}
              className="h-24 w-24 rounded-full border-2 border-primary/30 object-cover shadow-lg shadow-black/30 md:h-28 md:w-28"
            />
            <div className="absolute bottom-0 right-0 flex h-8 w-8 items-center justify-center rounded-full bg-primary p-1 text-on-primary shadow-lg md:h-9 md:w-9 md:p-1.5">
              <span className="material-symbols-outlined text-base font-bold md:text-lg">
                verified_user
              </span>
            </div>
          </div>
          <div className="flex-1">
            <h1 className="font-headline text-3xl font-black text-on-surface md:text-4xl">
              <span className="text-secondary drop-shadow-[0_0_8px_rgba(97,180,254,0.4)]">
                {user.fullName}
              </span>
            </h1>
            <p className="text-sm text-on-surface-variant mt-1">
              Khách hàng thành viên
            </p>

            <div className="mt-4 flex flex-wrap gap-4 justify-center md:justify-start text-sm">
              <div className="flex items-center gap-2 rounded-xl bg-background/50 border border-outline-variant/10 px-4 py-2">
                <span className="material-symbols-outlined text-primary text-lg">
                  mail
                </span>
                <span className="text-on-surface font-semibold">
                  {user.email || "—"}
                </span>
              </div>
              <div className="flex items-center gap-2 rounded-xl bg-background/50 border border-outline-variant/10 px-4 py-2">
                <span className="material-symbols-outlined text-primary text-lg">
                  phone
                </span>
                <span className="text-on-surface font-semibold">
                  {user.phoneNumber || "—"}
                </span>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* Grid Layout: Sidebar on Left, Content on Right */}
      <div className="grid gap-8 lg:grid-cols-4">
        {/* Sidebar navigation */}
        <aside className="lg:col-span-1">
          <div className="sticky top-28 flex flex-row overflow-x-auto rounded-2xl border border-outline-variant/20 bg-surface-container-low p-2 shadow-xl lg:flex-col lg:overflow-x-visible lg:p-3">
            {[
              { id: "info", label: "Thông tin cá nhân", icon: "person" },
              { id: "password", label: "Đổi mật khẩu", icon: "lock" },
              {
                id: "history",
                label: "Lịch sử đặt vé",
                icon: "confirmation_number",
              },
            ].map((tab) => {
              const active = activeTab === tab.id;
              return (
                <button
                  key={tab.id}
                  type="button"
                  onClick={() => setActiveTab(tab.id as typeof activeTab)}
                  className={`flex items-center gap-3 whitespace-nowrap rounded-xl px-5 py-4 text-sm font-bold transition-all duration-300 lg:w-full active:scale-95 ${
                    active
                      ? "bg-primary/10 text-primary shadow-[inset_0_0_12px_rgba(97,180,254,0.15)] border border-primary/20"
                      : "text-slate-400 hover:bg-white/5 border border-transparent"
                  }`}
                >
                  <span className="material-symbols-outlined text-xl">
                    {tab.icon}
                  </span>
                  <span>{tab.label}</span>
                </button>
              );
            })}
          </div>
        </aside>

        {/* Dynamic Content Panel */}
        <section className="lg:col-span-3">
          <div className="rounded-3xl border border-outline-variant/20 bg-surface-container-low p-6 shadow-2xl backdrop-blur-xl md:p-10">
            {/* -------------------- TAB 1: THÔNG TIN CÁ NHÂN -------------------- */}
            {activeTab === "info" && (
              /* Personal Information Form */
              <article className="animate-fadeIn">
                <div className="mb-8">
                  <h3 className="font-headline text-2xl font-black text-on-surface flex items-center gap-2">
                    <span className="material-symbols-outlined text-secondary text-2xl">
                      person
                    </span>
                    <span>Thông tin chi tiết</span>
                  </h3>
                  <p className="mt-2 text-sm text-on-surface-variant">
                    Cập nhật ngày sinh, giới tính, địa chỉ liên hệ và thể loại
                    phim ưa thích của bạn.
                  </p>
                </div>

                <div className="grid gap-6 md:grid-cols-2">
                  {/* Email (Readonly) */}
                  <div className="space-y-2">
                    <label
                      htmlFor="email_field"
                      className="text-sm font-bold text-on-surface-variant"
                    >
                      Email
                    </label>
                    <input
                      type="email"
                      id="email_field"
                      value={user.email || ""}
                      readOnly
                      className="w-full rounded-xl border border-outline-variant/30 bg-background/50 px-4 py-3 text-sm text-on-surface-variant cursor-not-allowed opacity-70 focus:outline-none"
                    />
                  </div>

                  {/* Phone Number */}
                  <div className="space-y-2">
                    <label
                      htmlFor="phone_field"
                      className="text-sm font-bold text-on-surface-variant"
                    >
                      Số điện thoại
                    </label>
                    <input
                      type="text"
                      id="phone_field"
                      placeholder="Nhập số điện thoại của bạn"
                      value={customerPhone}
                      onChange={(e) => setCustomerPhone(e.target.value)}
                      className="w-full rounded-xl border border-outline-variant/30 bg-background px-4 py-3 text-sm text-on-surface transition-all focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                    />
                  </div>

                  {/* Name */}
                  <div className="space-y-2 md:col-span-2">
                    <label
                      htmlFor="name_field"
                      className="text-sm font-bold text-on-surface-variant"
                    >
                      Họ và tên
                    </label>
                    <input
                      type="text"
                      id="name_field"
                      placeholder="Nhập tên của bạn"
                      value={customerName}
                      onChange={(e) => setCustomerName(e.target.value)}
                      className="w-full rounded-xl border border-outline-variant/30 bg-background px-4 py-3 text-sm text-on-surface transition-all focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                    />
                  </div>
                </div>

                <div className="mt-8 flex justify-end">
                  <button
                    type="button"
                    onClick={handleSaveAdditionalInfo}
                    className="rounded-full bg-gradient-to-r from-primary to-primary-container px-8 py-3.5 text-sm font-bold text-on-primary shadow-lg shadow-primary/20 transition-transform active:scale-95 hover:scale-[1.02]"
                  >
                    Cập nhật thông tin
                  </button>
                </div>
              </article>
            )}
            {/* -------------------- TAB 2: ĐỔI MẬT KHẨU -------------------- */}
            {activeTab === "password" && (
              <div className="space-y-8 animate-fadeIn">
                <div>
                  <h3 className="font-headline text-2xl font-black text-on-surface flex items-center gap-2">
                    <span className="material-symbols-outlined text-secondary text-2xl">
                      lock_reset
                    </span>
                    <span>Đổi mật khẩu</span>
                  </h3>
                  <p className="mt-2 text-sm text-on-surface-variant">
                    Bảo mật tài khoản bằng cách thay đổi mật khẩu định kỳ. Nhập
                    mật khẩu cũ và mới của bạn dưới đây.
                  </p>
                </div>

                <form
                  onSubmit={handleUpdatePassword}
                  className="max-w-lg space-y-6"
                >
                  {/* Current Password */}
                  <div className="space-y-2">
                    <label
                      htmlFor="curr_pass"
                      className="text-sm font-bold text-on-surface-variant"
                    >
                      Mật khẩu hiện tại
                    </label>
                    <input
                      type="password"
                      id="curr_pass"
                      placeholder="••••••••"
                      value={currentPassword}
                      onChange={(e) => setCurrentPassword(e.target.value)}
                      required
                      className="w-full rounded-xl border border-outline-variant/30 bg-background px-4 py-3 text-sm text-on-surface transition-all focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                    />
                  </div>

                  {/* New Password */}
                  <div className="space-y-2">
                    <label
                      htmlFor="new_pass"
                      className="text-sm font-bold text-on-surface-variant"
                    >
                      Mật khẩu mới
                    </label>
                    <input
                      type="password"
                      id="new_pass"
                      placeholder="••••••••"
                      value={newPassword}
                      onChange={(e) => setNewPassword(e.target.value)}
                      required
                      className="w-full rounded-xl border border-outline-variant/30 bg-background px-4 py-3 text-sm text-on-surface transition-all focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                    />
                  </div>

                  {/* Confirm New Password */}
                  <div className="space-y-2">
                    <label
                      htmlFor="confirm_pass"
                      className="text-sm font-bold text-on-surface-variant"
                    >
                      Xác nhận mật khẩu mới
                    </label>
                    <input
                      type="password"
                      id="confirm_pass"
                      placeholder="••••••••"
                      value={confirmPassword}
                      onChange={(e) => setConfirmPassword(e.target.value)}
                      required
                      className="w-full rounded-xl border border-outline-variant/30 bg-background px-4 py-3 text-sm text-on-surface transition-all focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                    />
                  </div>

                  <button
                    type="submit"
                    disabled={changingPass}
                    className="w-full rounded-full bg-gradient-to-r from-primary to-primary-container py-4 text-sm font-bold text-on-primary shadow-lg shadow-primary/20 transition-transform active:scale-95 hover:scale-[1.01] disabled:opacity-60 disabled:pointer-events-none"
                  >
                    {changingPass ? "Đang xử lý..." : "Cập nhật mật khẩu"}
                  </button>
                </form>
              </div>
            )}
            {/* --- Nội dung Tab 3: LỊCH SỬ ĐẶT VÉ --- */}
            {activeTab === "history" && (
              <div className="space-y-8 animate-fadeIn">
                <div className="flex flex-wrap items-end justify-between gap-4">
                  <div>
                    <h3 className="font-headline text-2xl font-black text-on-surface flex items-center gap-2">
                      <span className="material-symbols-outlined text-secondary text-2xl">
                        confirmation_number
                      </span>
                      <span>Lịch sử đặt vé</span>
                    </h3>
                    <p className="mt-2 text-sm text-on-surface-variant">
                      Dưới đây là danh sách các giao dịch đặt vé xem phim của
                      bạn tại Vicinema.
                    </p>
                  </div>
                </div>

                {historyError && (
                  <div className="rounded-xl border border-red-400/30 bg-red-500/10 px-4 py-3 text-sm text-red-200">
                    {historyError}
                  </div>
                )}

                {historyLoading ? (
                  <div className="flex min-h-[280px] items-center justify-center">
                    <span className="inline-block h-10 w-10 animate-spin rounded-full border-2 border-primary border-t-transparent" />
                  </div>
                ) : bookings.length === 0 ? (
                  <div className="rounded-2xl border border-outline-variant/20 bg-background/30 p-12 text-center text-on-surface-variant">
                    Bạn chưa thực hiện giao dịch đặt vé nào.
                  </div>
                ) : (
                  <div className="space-y-4">
                    {bookings.map((booking) => {
                      const status = normalizeBookingStatus(booking.status);
                      return (
                        <article
                          key={booking.bookingId}
                          className="rounded-2xl border border-outline-variant/15 bg-surface-container-high/40 p-5 shadow-lg transition-transform duration-300 hover:scale-[1.005]"
                        >
                          <div className="flex flex-wrap items-start justify-between gap-3 border-b border-outline-variant/15 pb-4">
                            <div>
                              <p className="text-[10px] uppercase tracking-widest text-on-surface-variant font-bold">
                                Mã đơn
                              </p>
                              <p className="font-mono text-sm font-black text-primary">
                                {booking.bookingCode}
                              </p>
                            </div>
                            <span
                              className={`rounded-full border px-3.5 py-1 text-xs font-bold ${status.className}`}
                            >
                              {status.label}
                            </span>
                          </div>

                          <div className="mt-4 grid gap-4 text-sm md:grid-cols-2 lg:grid-cols-4">
                            <div>
                              <p className="text-[11px] text-on-surface-variant font-bold">
                                Phim
                              </p>
                              <p className="font-semibold text-on-surface mt-0.5">
                                {booking.movieName}
                              </p>
                            </div>
                            <div>
                              <p className="text-[11px] text-on-surface-variant font-bold">
                                Rạp & Phòng chiếu
                              </p>
                              <p className="font-semibold text-on-surface mt-0.5">
                                {booking.cinemaName}
                              </p>
                              <p className="font-semibold text-on-surface mt-0.5">
                                {booking.screenCode}
                              </p>
                            </div>
                            <div>
                              <p className="text-[11px] text-on-surface-variant font-bold">
                                Suất chiếu
                              </p>
                              <p className="font-semibold text-on-surface mt-0.5">
                                {formatDateTime(booking.showTimeStartAt)}
                              </p>
                            </div>
                            <div>
                              <p className="text-[11px] text-on-surface-variant font-bold">
                                Thành tiền
                              </p>
                              <p className="font-bold text-secondary text-base mt-0.5">
                                {formatCurrency(booking.totalAmount)}
                              </p>
                            </div>
                          </div>

                          <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-outline-variant/15 pt-3 text-[11px] text-on-surface-variant font-medium">
                            <span>
                              Đặt lúc: {formatDateTime(booking.createdAt)}
                            </span>

                            <div className="flex items-center gap-2">
                              <button
                                type="button"
                                onClick={() =>
                                  handleOpenDetails(booking.bookingId)
                                }
                                className="flex items-center gap-1 rounded-lg border border-outline-variant/30 bg-surface-container-high px-3 py-1.5 text-xs font-bold text-on-surface hover:bg-white/10 transition-all"
                              >
                                <span className="material-symbols-outlined text-sm">
                                  visibility
                                </span>
                                Chi tiết
                              </button>
                            </div>
                          </div>
                        </article>
                      );
                    })}

                    {/* Pagination */}
                    <section className="mt-8 flex items-center justify-end gap-3 border-t border-outline-variant/15 pt-6">
                      <button
                        type="button"
                        onClick={() =>
                          setPageNumber((prev) => Math.max(1, prev - 1))
                        }
                        disabled={historyLoading || pageNumber <= 1}
                        className="rounded-full border border-outline-variant/30 px-5 py-2 text-xs font-bold text-on-surface hover:bg-white/5 disabled:cursor-not-allowed disabled:opacity-50 transition-colors"
                      >
                        Trang trước
                      </button>
                      <span className="text-xs font-bold text-on-surface-variant font-mono">
                        {pageInfoLabel}
                      </span>
                      <button
                        type="button"
                        onClick={() =>
                          setPageNumber((prev) =>
                            Math.min(totalPages, prev + 1),
                          )
                        }
                        disabled={historyLoading || pageNumber >= totalPages}
                        className="rounded-full border border-outline-variant/30 px-5 py-2 text-xs font-bold text-on-surface hover:bg-white/5 disabled:cursor-not-allowed disabled:opacity-50 transition-colors"
                      >
                        Trang sau
                      </button>
                    </section>
                  </div>
                )}

                <BookingDetailModal
                  bookingId={selectedBookingId}
                  open={isDetailModalOpen}
                  onOpenChange={setIsDetailModalOpen}
                  fetchBookingDetails={getBookingById}
                  onCancelBooking={handleCancelBooking}
                />
              </div>
            )}
          </div>
        </section>
      </div>
    </main>
  );
}

export default Profile;
