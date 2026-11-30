import React, { useState } from "react";
import { AdminLayout } from "../components/AdminLayout";
import type {
  AdminBookingItemDto,
  AdminBookingStatus,
} from "../types/BookingAdmin";
import { useToast } from "../../shared/contexts/ToastContext";
import { AdminBookingDetailModal } from "../components/AdminBookingDetailModal";
import { QRScannerModal } from "../components/QRScannerModal";
import { downloadCheckinPassPdf } from "../../shared/lib/checkinPdf";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import {
  useAdminBookings,
  useCheckInBookingMutation,
  useCancelBookingMutation,
} from "../hooks/useAdminBookings";
import { formatDateTime } from "../../shared/helpers/formatHelper";

const STATUS_CONFIG: Record<
  AdminBookingStatus,
  { label: string; bg: string; text: string; dot: string; icon: string }
> = {
  Confirmed: {
    label: "Đã xác nhận",
    bg: "bg-emerald-500/10 border-emerald-500/20",
    text: "text-emerald-400",
    dot: "bg-emerald-400",
    icon: "confirmation_number",
  },
  CheckedIn: {
    label: "Đã soát vé",
    bg: "bg-sky-500/10 border-sky-500/20",
    text: "text-sky-400",
    dot: "bg-sky-400",
    icon: "task_alt",
  },
  Pending: {
    label: "Chờ thanh toán",
    bg: "bg-amber-500/10 border-amber-500/20",
    text: "text-amber-400",
    dot: "bg-amber-400",
    icon: "pending",
  },
  Cancelled: {
    label: "Đã hủy",
    bg: "bg-rose-500/10 border-rose-500/20",
    text: "text-rose-400",
    dot: "bg-rose-400",
    icon: "cancel",
  },
  Expired: {
    label: "Đã hết hạn",
    bg: "bg-slate-500/10 border-slate-500/20",
    text: "text-slate-300",
    dot: "bg-slate-400",
    icon: "timer_off",
  },
};

export const BookingManagement: React.FC = () => {
  const { success, error: toastError, info } = useToast();

  // Filters
  const [pageNumber, setPageNumber] = useState<number>(1);
  const [pageSize] = useState<number>(10);
  const [search, setSearch] = useState<string>("");
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [dateFilter, setDateFilter] = useState<string>("");

  // TanStack Query: data fetching & mutations
  const { data, isLoading, isFetching, refetch } = useAdminBookings({
    pageNumber,
    pageSize,
    search,
    statusFilter,
    dateFilter,
  });

  const checkInMutation = useCheckInBookingMutation();
  const cancelMutation = useCancelBookingMutation();

  const bookings = data?.items ?? [];
  const totalItems = data?.totalItems ?? 0;
  const totalPages = data?.totalPages ?? 1;

  // Modals
  const [selectedBooking, setSelectedBooking] =
    useState<AdminBookingItemDto | null>(null);
  const [isDetailModalOpen, setIsDetailModalOpen] = useState<boolean>(false);
  const [isScannerModalOpen, setIsScannerModalOpen] = useState<boolean>(false);

  // Handle Check-in from Modal
  const handleCheckInFromCode = async (code: string) => {
    try {
      const res = await checkInMutation.mutateAsync(code);
      if (res.success) {
        success(res.message || `Soát vé thành công!`);
        setIsDetailModalOpen(false);
        setSelectedBooking(null);
      }
    } catch (err: unknown) {
      toastError(getApiErrorMessage(err, "Soát vé thất bại"));
      throw err;
    }
  };

  // Handle Cancel Booking
  const handleCancel = async (booking: AdminBookingItemDto) => {
    const ok = window.confirm(
      `Bạn có chắc chắn muốn hủy đơn vé #${booking.bookingCode} của khách ${booking.customerName}?`,
    );
    if (!ok) return;

    try {
      await cancelMutation.mutateAsync(booking.bookingId);
      success("Đã hủy đơn đặt vé thành công.");
    } catch (error) {
      toastError(getApiErrorMessage(error, "Lỗi hệ thống khi hủy đơn vé."));
    }
  };

  // Handle Download PDF directly
  const handleDownloadPdf = async (booking: AdminBookingItemDto) => {
    try {
      info("Đang tạo file vé PDF chuẩn bị in...");
      const seatsStr = booking.seats.map((s) => s.seatCode).join(", ");
      await downloadCheckinPassPdf({
        bookingId: booking.checkInCode || booking.bookingCode,
        movie: booking.movieName,
        screen: `${booking.screenCode} (${booking.screenType})`,
        cinema: booking.cinemaName,
        startAt: `${booking.showTimeStartAt} - ${new Date(
          booking.showTimeDate,
        ).toLocaleDateString("vi-VN")}`,
        seats: seatsStr,
        finalAmount: booking.totalAmount,
        concessions: booking.concessions?.map((c) => ({
          name: c.name,
          quantity: c.quantity,
          amount: c.amount,
        })),
      });
      success("Đã tải xuống vé PDF thành công!");
    } catch (err: unknown) {
      console.error(err);
      toastError("Không thể tạo file PDF vé.");
    }
  };

  // Reset Filters
  const handleResetFilters = () => {
    setSearch("");
    setStatusFilter("all");
    setDateFilter("");
    setPageNumber(1);
  };

  return (
    <AdminLayout
      title="Quản Lý Đặt Vé & Soát Vé QR"
      subtitle="Tra cứu đơn hàng, soát vé QR tại quầy và quản lý vé xem phim trên toàn hệ thống"
    >
      <div className="space-y-6">
        {/* Top Fast Action: Soát vé QR tại quầy Banner */}
        <div className="relative overflow-hidden rounded-2xl border border-primary/20 bg-gradient-to-r from-primary/10 via-[#161a21] to-secondary/10 p-5 shadow-2xl backdrop-blur-xl">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="flex items-center gap-4">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-primary to-secondary text-background shadow-lg shadow-primary/20">
                <span className="material-symbols-outlined text-2xl font-bold">
                  qr_code_scanner
                </span>
              </div>
              <div>
                <h2 className="text-base font-bold text-on-surface">
                  Trạm Soát Vé Nhanh (QR Scanner & Check-in)
                </h2>
                <p className="text-xs text-on-surface-variant">
                  Quét mã QR từ vé điện tử của khách hàng hoặc nhập mã 10 ký tự để soát vé vào phòng chiếu ngay lập tức.
                </p>
              </div>
            </div>

            <button
              type="button"
              onClick={() => setIsScannerModalOpen(true)}
              className="inline-flex shrink-0 items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-secondary px-5 py-3 text-xs font-bold uppercase tracking-wider text-background shadow-lg shadow-primary/25 transition-all hover:brightness-110 active:scale-95"
            >
              <span className="material-symbols-outlined text-lg">barcode_scanner</span>
              <span>Mở Máy Quét QR</span>
            </button>
          </div>
        </div>

        {/* Filter Bar */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-2xl">
          <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-4">
            {/* Search Input */}
            <div className="relative lg:col-span-2">
              <span className="material-symbols-outlined absolute left-3 top-1/2 -translate-y-1/2 text-lg text-on-surface-variant">
                search
              </span>
              <input
                type="text"
                value={search}
                onChange={(e) => {
                  setSearch(e.target.value);
                  setPageNumber(1);
                }}
                placeholder="Tìm mã đơn, mã vé QR, tên khách, SĐT, tên phim..."
                className="w-full rounded-xl border border-white/10 bg-white/5 py-2.5 pl-10 pr-4 text-xs text-on-surface placeholder:text-on-surface-variant/40 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>

            {/* Status Filter */}
            <div>
              <select
                value={statusFilter}
                onChange={(e) => {
                  setStatusFilter(e.target.value);
                  setPageNumber(1);
                }}
                className="w-full rounded-xl border border-white/10 bg-[#161a21] px-3 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="all">Tất cả trạng thái vé</option>
                <option value="Confirmed">Đã xác nhận</option>
                <option value="CheckedIn">Đã soát vé</option>
                <option value="Pending">Chờ thanh toán</option>
                <option value="Cancelled">Đã hủy đơn</option>
                <option value="Expired">Đã hết hạn</option>
              </select>
            </div>

            {/* Actions: Reset & Refresh */}
            <div className="flex items-center gap-2">
              <button
                type="button"
                onClick={handleResetFilters}
                className="flex flex-1 items-center justify-center gap-1.5 rounded-xl border border-white/10 bg-white/5 px-3 py-2.5 text-xs font-semibold text-on-surface-variant transition-colors hover:bg-white/10 hover:text-on-surface"
                title="Đặt lại bộ lọc"
              >
                <span className="material-symbols-outlined text-base">restart_alt</span>
                <span>Đặt lại</span>
              </button>

              <button
                type="button"
                onClick={() => refetch()}
                className="flex h-10 w-10 items-center justify-center rounded-xl border border-white/10 bg-white/5 text-on-surface-variant transition-colors hover:bg-white/10 hover:text-on-surface"
                title="Làm mới dữ liệu qua TanStack Query"
              >
                <span className={`material-symbols-outlined text-base ${isFetching ? "animate-spin text-primary" : ""}`}>
                  sync
                </span>
              </button>
            </div>
          </div>
        </div>

        {/* Bookings Table Card */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left">
              <thead>
                <tr className="border-b border-white/5 bg-white/[0.02]">
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Mã Đơn / Check-in
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Khách Hàng
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Phim & Suất Chiếu
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Ghế
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-right">
                    Tổng Tiền
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-center">
                    Trạng Thái
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-right">
                    Thao Tác
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-white/5 text-xs">
                {isLoading ? (
                  <tr>
                    <td colSpan={7} className="py-16 text-center text-on-surface-variant">
                      <div className="flex flex-col items-center justify-center gap-3">
                        <span className="material-symbols-outlined animate-spin text-3xl text-primary">
                          progress_activity
                        </span>
                        <p className="text-xs">Đang tải danh sách đơn đặt vé...</p>
                      </div>
                    </td>
                  </tr>
                ) : bookings.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-16 text-center text-on-surface-variant">
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined text-4xl text-on-surface-variant/40">
                          inbox
                        </span>
                        <p className="font-semibold text-on-surface">Không có đơn đặt vé nào</p>
                        <p className="text-xs text-on-surface-variant/70">
                          Thử thay đổi từ khóa tìm kiếm hoặc bỏ chọn các bộ lọc.
                        </p>
                      </div>
                    </td>
                  </tr>
                ) : (
                  bookings.map((booking) => {
                    const statusInfo =
                      STATUS_CONFIG[booking.status] || STATUS_CONFIG.Pending;

                    return (
                      <tr
                        key={booking.bookingId}
                        className="transition-colors hover:bg-white/[0.02]"
                      >
                        {/* Booking Code & Check-in Code */}
                        <td className="px-6 py-4">
                          <div className="space-y-1">
                            <div className="flex items-center gap-2">
                              <span className="font-mono font-bold text-on-surface">
                                #{booking.bookingCode}
                              </span>
                            </div>
                            {(booking.status === "Confirmed" ||
                              booking.status === "CheckedIn") &&
                            booking.checkInCode ? (
                              <div className="inline-flex items-center gap-1 rounded bg-secondary/10 px-2 py-0.5 font-mono text-[11px] font-semibold tracking-wider text-secondary">
                                <span className="material-symbols-outlined text-[13px]">
                                  qr_code
                                </span>
                                <span>{booking.checkInCode}</span>
                              </div>
                            ) : (
                              <span className="inline-flex items-center gap-1 text-[11px] text-on-surface-variant/40 italic">
                                <span className="material-symbols-outlined text-[13px]">
                                  {booking.status === "Cancelled"
                                    ? "block"
                                    : "pending"}
                                </span>
                                <span>
                                  {booking.status === "Cancelled"
                                    ? "Không có QR"
                                    : "Chưa cấp QR"}
                                </span>
                              </span>
                            )}
                            <p className="text-[10px] text-on-surface-variant/60">
                              {new Date(booking.createdAt).toLocaleString(
                                "vi-VN",
                                {
                                  hour: "2-digit",
                                  minute: "2-digit",
                                  day: "2-digit",
                                  month: "2-digit",
                                  year: "numeric",
                                },
                              )}
                            </p>
                          </div>
                        </td>

                        {/* Customer Info */}
                        <td className="px-6 py-4">
                          <div className="space-y-0.5">
                            <p className="font-semibold text-on-surface">
                              {booking.customerName}
                            </p>
                            <p className="text-[11px] text-on-surface-variant">
                              {booking.customerPhoneNumber}
                            </p>
                            <p className="text-[10px] text-on-surface-variant/60 truncate max-w-[150px]">
                              {booking.customerEmail}
                            </p>
                          </div>
                        </td>

                        {/* Movie & Showtime */}
                        <td className="px-6 py-4">
                          <div className="space-y-1 max-w-[220px]">
                            <p
                              className="font-bold text-on-surface line-clamp-1"
                              title={booking.movieName}
                            >
                              {booking.movieName}
                            </p>
                            <div className="flex items-center gap-1.5 text-[11px] text-primary">
                              <span className="material-symbols-outlined text-[13px]">
                                schedule
                              </span>
                              <span>
                                {formatDateTime(booking.showTimeStartAt)} 
                              </span>
                            </div>
                            <p className="text-[10px] text-on-surface-variant truncate">
                              {booking.cinemaName} • {booking.screenCode} ({booking.screenType})
                            </p>
                          </div>
                        </td>

                        {/* Seats & Concessions */}
                        <td className="px-6 py-4">
                          <div className="space-y-1.5">
                            <div className="flex flex-wrap gap-1">
                              {booking.seats.map((s, idx) => (
                                <span
                                  key={idx}
                                  className="inline-block rounded border border-primary/20 bg-primary/10 px-1.5 py-0.5 font-mono text-[10px] font-bold text-primary"
                                >
                                  {s.seatCode}
                                </span>
                              ))}
                            </div>
                          </div>
                        </td>

                        {/* Total Amount */}
                        <td className="px-6 py-4 text-right">
                          <div className="space-y-0.5">
                            <p className="font-mono font-bold text-secondary text-sm">
                              {booking.totalAmount.toLocaleString("vi-VN")} đ
                            </p>
                          </div>
                        </td>

                        {/* Status Badge */}
                        <td className="px-6 py-4 text-center">
                          <div className="inline-flex flex-col items-center gap-1">
                            <span
                              className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-[11px] font-bold ${statusInfo.bg} ${statusInfo.text}`}
                            >
                              <span
                                className={`h-1.5 w-1.5 rounded-full ${statusInfo.dot}`}
                              />
                              <span>{statusInfo.label}</span>
                            </span>
                            {booking.checkedInAt && (
                              <span className="text-[10px] text-sky-400/80">
                                Vào rạp:{" "}
                                {new Date(booking.checkedInAt).toLocaleTimeString(
                                  "vi-VN",
                                  {
                                    hour: "2-digit",
                                    minute: "2-digit",
                                  },
                                )}
                              </span>
                            )}
                          </div>
                        </td>

                        {/* Actions */}
                        <td className="px-6 py-4 text-right">
                          <div className="flex items-center justify-end gap-1.5">                   
                            {/* Ticket Detail / QR Code View */}
                            <button
                              type="button"
                              onClick={() => {
                                setSelectedBooking(booking);
                                setIsDetailModalOpen(true);
                              }}
                              title="Xem chi tiết vé & mã QR"
                              className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-on-surface-variant transition-colors hover:bg-white/10 hover:text-white"
                            >
                              <span className="material-symbols-outlined text-lg">
                                qr_code_2
                              </span>
                            </button>

                            {/* Download / Print PDF Pass (only for Confirmed / CheckedIn) */}
                            {(booking.status === "Confirmed" ||
                              booking.status === "CheckedIn") && (
                              <button
                                type="button"
                                onClick={() => handleDownloadPdf(booking)}
                                title="In / Tải vé PDF"
                                className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-on-surface-variant transition-colors hover:bg-white/10 hover:text-secondary"
                              >
                                <span className="material-symbols-outlined text-lg">
                                  print
                                </span>
                              </button>
                            )}

                            {/* Cancel option for pending */}
                            {booking.status === "Pending" && (
                              <button
                                type="button"
                                onClick={() => handleCancel(booking)}
                                title="Hủy đơn vé"
                                className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-rose-400 transition-colors hover:bg-rose-500/20"
                              >
                                <span className="material-symbols-outlined text-lg">
                                  cancel
                                </span>
                              </button>
                            )}
                          </div>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>

          {/* Pagination */}
          {!isLoading && totalItems > 0 && (
            <div className="flex flex-col items-center justify-between gap-4 border-t border-white/5 px-6 py-4 sm:flex-row">
              <p className="text-xs text-on-surface-variant">
                Hiển thị{" "}
                <span className="font-semibold text-on-surface">
                  {(pageNumber - 1) * pageSize + 1}
                </span>{" "}
                đến{" "}
                <span className="font-semibold text-on-surface">
                  {Math.min(pageNumber * pageSize, totalItems)}
                </span>{" "}
                trên{" "}
                <span className="font-semibold text-on-surface">
                  {totalItems}
                </span>{" "}
                đơn vé
              </p>

              <div className="flex items-center gap-2">
                <button
                  type="button"
                  disabled={pageNumber <= 1}
                  onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                  className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/10 bg-white/5 text-on-surface transition-colors hover:bg-white/10 disabled:opacity-40 disabled:hover:bg-white/5"
                >
                  <span className="material-symbols-outlined text-base">
                    chevron_left
                  </span>
                </button>

                <div className="flex items-center gap-1">
                  {Array.from({ length: totalPages }, (_, i) => i + 1).map(
                    (p) => (
                      <button
                        key={p}
                        type="button"
                        onClick={() => setPageNumber(p)}
                        className={`flex h-8 w-8 items-center justify-center rounded-lg text-xs font-semibold transition-colors ${
                          p === pageNumber
                            ? "bg-primary text-background font-bold"
                            : "border border-white/5 bg-white/5 text-on-surface-variant hover:bg-white/10 hover:text-white"
                        }`}
                      >
                        {p}
                      </button>
                    ),
                  )}
                </div>

                <button
                  type="button"
                  disabled={pageNumber >= totalPages}
                  onClick={() =>
                    setPageNumber((p) => Math.min(totalPages, p + 1))
                  }
                  className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/10 bg-white/5 text-on-surface transition-colors hover:bg-white/10 disabled:opacity-40 disabled:hover:bg-white/5"
                >
                  <span className="material-symbols-outlined text-base">
                    chevron_right
                  </span>
                </button>
              </div>
            </div>
          )}
        </div>

        {/* Modal Chi Tiết Vé & QR Code */}
        {selectedBooking && (
          <AdminBookingDetailModal
            isOpen={isDetailModalOpen}
            booking={selectedBooking}
            onClose={() => {
              setIsDetailModalOpen(false);
              setSelectedBooking(null);
            }}
            onCheckIn={handleCheckInFromCode}
            onCancel={async (bookingId) => {
              try {
                await cancelMutation.mutateAsync(bookingId);
                success("Đã hủy đơn đặt vé thành công.");
                setIsDetailModalOpen(false);
              } catch (error) {
                toastError(
                  getApiErrorMessage(error, "Lỗi hệ thống khi hủy đơn vé."),
                );
              }
            }}
          />
        )}

        {/* Modal Quét QR Soát Vé Tại Quầy */}
        <QRScannerModal
          isOpen={isScannerModalOpen}
          onClose={() => setIsScannerModalOpen(false)}
          onSuccess={() => {
            // TanStack Query tự động invalidate qua mutation
          }}
        />
      </div>
    </AdminLayout>
  );
};

export default BookingManagement;
