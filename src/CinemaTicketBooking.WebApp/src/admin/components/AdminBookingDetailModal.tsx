import React, { useEffect, useState } from "react";
import QRCode from "qrcode";
import type { AdminBookingItemDto } from "../types/BookingAdmin";
import { downloadCheckinPassPdf } from "../../shared/lib/checkinPdf";
import { useToast } from "../../shared/contexts/ToastContext";
import { formatDateTime } from "../../shared/helpers/formatHelper";

interface AdminBookingDetailModalProps {
  isOpen: boolean;
  booking: AdminBookingItemDto | null;
  onClose: () => void;
  onCheckIn: (code: string) => Promise<void>;
  onCancel?: (bookingId: string) => Promise<void>;
}

export const AdminBookingDetailModal: React.FC<AdminBookingDetailModalProps> = ({
  isOpen,
  booking,
  onClose,
  onCheckIn,
  onCancel,
}) => {
  const { success, error: toastError } = useToast();
  const [qrDataUrl, setQrDataUrl] = useState<string | null>(null);
  const [isCheckingIn, setIsCheckingIn] = useState(false);
  const [isDownloading, setIsDownloading] = useState(false);

  const isPaid =
    booking !== null &&
    (booking.status === "Confirmed" || booking.status === "CheckedIn");

  useEffect(() => {
    if (booking && isPaid && booking.checkInCode) {
      const code = booking.checkInCode || booking.bookingCode;
      QRCode.toDataURL(code, {
        width: 260,
        margin: 2,
        color: {
          dark: "#0b0e14",
          light: "#ffffff",
        },
      })
        .then((url) => setQrDataUrl(url))
        .catch(() => setQrDataUrl(null));
    } else {
      setQrDataUrl(null);
    }
  }, [booking, isOpen, isPaid]);

  if (!isOpen || !booking) return null;

  const handleConfirmCheckIn = async () => {
    try {
      setIsCheckingIn(true);
      await onCheckIn(booking.checkInCode || booking.bookingCode);
    } finally {
      setIsCheckingIn(false);
    }
  };

  const handleDownloadPdf = async () => {
    try {
      setIsDownloading(true);
      const seatsStr = booking.seats.map((s) => s.seatCode).join(", ");
      await downloadCheckinPassPdf({
        bookingId: booking.checkInCode || booking.bookingCode,
        movie: booking.movieName,
        screen: `${booking.screenCode} (${booking.screenType})`,
        cinema: booking.cinemaName,
        startAt: `${formatDateTime(booking.showTimeStartAt)}`,
        seats: seatsStr,
        finalAmount: booking.totalAmount,
        concessions: booking.concessions.map((c) => ({
          name: c.name,
          quantity: c.quantity,
          amount: c.amount,
        })),
      });
      success("Đã xuất file vé điện tử PDF thành công!");
    } catch {
      toastError("Không thể tạo file PDF vé.");
    } finally {
      setIsDownloading(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/80 backdrop-blur-md overflow-y-auto animate-in fade-in duration-200">
      <div className="relative w-full max-w-2xl rounded-3xl border border-white/10 bg-[#161a21] shadow-2xl my-8 overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-white/5 px-6 py-4">
          <div className="flex items-center gap-3">
            <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary/20 text-primary">
              <span className="material-symbols-outlined text-xl">
                confirmation_number
              </span>
            </span>
            <div>
              <h3 className="font-headline text-lg font-bold text-on-surface flex items-center gap-2">
                <span>VÉ ĐIỆN TỬ & CHI TIẾT ĐƠN HÀNG</span>
              </h3>
              <p className="text-xs text-on-surface-variant font-mono">
                Mã đơn: {booking.bookingCode}
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="flex h-8 w-8 items-center justify-center rounded-lg text-slate-400 hover:bg-white/5 hover:text-white"
          >
            <span className="material-symbols-outlined text-xl">close</span>
          </button>
        </div>

        {/* Body Content */}
        <div className="p-6 sm:p-8 space-y-6 max-h-[75vh] overflow-y-auto">
          {/* Top Section: Movie Info & QR Code */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-6 items-center rounded-2xl border border-white/5 bg-white/[0.02] p-5">
            {/* QR Code Container */}
            {isPaid && booking.checkInCode ? (
              <div className="flex flex-col items-center justify-center p-3 bg-white rounded-2xl shadow-xl border border-white/20">
                {qrDataUrl ? (
                  <img
                    src={qrDataUrl}
                    alt="QR Code"
                    className="w-36 h-36 object-contain"
                  />
                ) : (
                  <div className="w-36 h-36 flex items-center justify-center bg-slate-100 text-slate-400">
                    <span className="material-symbols-outlined text-4xl">
                      qr_code_2
                    </span>
                  </div>
                )}
                <div className="mt-2 text-center">
                  <span className="text-[10px] uppercase font-bold text-slate-500 tracking-wider block">
                    Mã Check-in
                  </span>
                  <span className="font-mono font-black text-sm text-slate-900 tracking-wider">
                    {booking.checkInCode}
                  </span>
                </div>
              </div>
            ) : (
              <div className="flex flex-col items-center justify-center p-5 rounded-2xl border border-dashed border-white/10 bg-white/[0.02] text-center min-h-[190px]">
                <div
                  className={`flex h-12 w-12 items-center justify-center rounded-2xl mb-2 ${
                    booking.status === "Cancelled"
                      ? "bg-rose-500/10 text-rose-400"
                      : booking.status === "Expired"
                        ? "bg-slate-500/10 text-slate-300"
                        : "bg-amber-500/10 text-amber-400"
                  }`}
                >
                  <span className="material-symbols-outlined text-2xl">
                    {booking.status === "Cancelled"
                      ? "block"
                      : booking.status === "Expired"
                        ? "timer_off"
                        : "hourglass_top"}
                  </span>
                </div>
                <p className="text-xs font-bold text-on-surface">
                  {booking.status === "Cancelled" || booking.status === "Expired"
                    ? "Không có mã QR"
                    : "Chưa cấp mã QR"}
                </p>
                <p className="text-[11px] text-on-surface-variant/70 mt-1 max-w-[170px] leading-relaxed">
                  {booking.status === "Cancelled"
                    ? "Đơn hàng đã bị hủy. Vé và mã QR không còn giá trị sử dụng."
                    : booking.status === "Expired"
                      ? "Đơn hàng đã hết thời hạn thanh toán và ghế đã được mở lại."
                      : "Đơn hàng chưa thanh toán. Mã QR soát vé sẽ được phát hành sau khi thanh toán thành công."}
                </p>
              </div>
            )}

            {/* Movie Info */}
            <div className="sm:col-span-2 space-y-3">
              <div className="flex items-start gap-3.5">
                <img
                  src={booking.movieThumbnailUrl}
                  alt={booking.movieName}
                  className="w-16 h-22 object-cover rounded-xl border border-white/10 shadow-md flex-shrink-0"
                />
                <div className="space-y-1">
                  <h4 className="font-headline font-bold text-base text-on-surface">
                    {booking.movieName}
                  </h4>
                  <p className="text-xs text-primary font-bold">
                    {booking.cinemaName}
                  </p>
                  <p className="text-xs text-slate-400">
                    Phòng chiếu:{" "}
                    <strong className="text-slate-200">
                      {booking.screenCode}
                    </strong>{" "}
                    ({booking.screenType})
                  </p>
                  <p className="text-xs text-secondary font-mono font-bold">
                    {new Date(booking.showTimeDate).toLocaleDateString("vi-VN", {
                      weekday: "long"
                    })} •{" "}
                    {formatDateTime(booking.showTimeStartAt)}
                  </p>
                </div>
              </div>

              {/* Status Badge */}
              <div className="pt-2 flex items-center gap-3">
                <span className="text-xs text-slate-400">Trạng thái:</span>
                {booking.status === "Confirmed" && (
                  <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                    <span className="material-symbols-outlined text-sm">
                      verified
                    </span>
                    Đã thanh toán (Sẵn sàng soát vé)
                  </span>
                )}
                {booking.status === "CheckedIn" && (
                  <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold bg-secondary/10 text-secondary border border-secondary/20">
                    <span className="material-symbols-outlined text-sm">
                      done_all
                    </span>
                    Đã Check-in vào rạp
                  </span>
                )}
                {booking.status === "Pending" && (
                  <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold bg-amber-500/10 text-amber-400 border border-amber-500/20">
                    <span className="material-symbols-outlined text-sm">
                      pending
                    </span>
                    Chờ thanh toán
                  </span>
                )}
                {booking.status === "Cancelled" && (
                  <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold bg-red-500/10 text-red-400 border border-red-500/20">
                    <span className="material-symbols-outlined text-sm">
                      cancel
                    </span>
                    Đã hủy đơn
                  </span>
                )}
                {booking.status === "Expired" && (
                  <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold bg-slate-500/10 text-slate-300 border border-slate-500/20">
                    <span className="material-symbols-outlined text-sm">
                      timer_off
                    </span>
                    Đã hết hạn
                  </span>
                )}
              </div>
            </div>
          </div>

          {/* Customer Details */}
          <div className="rounded-2xl border border-white/5 bg-surface-container/50 p-4 space-y-2 text-xs">
            <h5 className="font-bold text-slate-300 uppercase tracking-wider text-[11px] flex items-center gap-1.5">
              <span className="material-symbols-outlined text-sm text-primary">
                person
              </span>
              Thông tin khách hàng
            </h5>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-2 text-slate-300">
              <div>
                <span className="text-slate-500 block">Họ và tên:</span>
                <span className="font-semibold text-slate-100">
                  {booking.customerName}
                </span>
              </div>
              <div>
                <span className="text-slate-500 block">Số điện thoại:</span>
                <span className="font-mono font-semibold text-slate-100">
                  {booking.customerPhoneNumber || "---"}
                </span>
              </div>
              <div>
                <span className="text-slate-500 block">Email:</span>
                <span className="font-mono text-slate-100 truncate block">
                  {booking.customerEmail || "---"}
                </span>
              </div>
            </div>
          </div>

          {/* Seats & Concessions Breakdown */}
          <div className="rounded-2xl border border-white/5 bg-surface-container/50 p-4 space-y-3 text-xs">
            <h5 className="font-bold text-slate-300 uppercase tracking-wider text-[11px] flex items-center gap-1.5">
              <span className="material-symbols-outlined text-sm text-secondary">
                event_seat
              </span>
              Danh sách ghế & Dịch vụ đi kèm
            </h5>

            {/* Seats Badges */}
            <div className="space-y-1">
              <span className="text-slate-400 text-[11px]">Ghế đã đặt:</span>
              <div className="flex flex-wrap gap-2 pt-1">
                {booking.seats.map((seat, idx) => (
                  <span
                    key={idx}
                    className="inline-flex items-center gap-1.5 px-3 py-1 rounded-xl bg-primary/10 border border-primary/30 text-primary font-mono font-bold text-xs"
                  >
                    <span className="material-symbols-outlined text-sm">chair</span>
                    Ghế {seat.seatCode}
                    <span className="text-[10px] text-slate-400 font-sans font-normal">
                      ({seat.price.toLocaleString()}₫)
                    </span>
                  </span>
                ))}
              </div>
            </div>

            {/* Concessions */}
            {booking.concessions && booking.concessions.length > 0 && (
              <div className="space-y-1 pt-2 border-t border-white/5">
                <span className="text-slate-400 text-[11px]">Bắp nước / Combo:</span>
                <div className="space-y-1.5 pt-1">
                  {booking.concessions.map((con, idx) => (
                    <div
                      key={idx}
                      className="flex items-center justify-between text-slate-300 bg-white/[0.02] p-2 rounded-lg"
                    >
                      <span className="flex items-center gap-1.5 font-medium">
                        <span className="material-symbols-outlined text-xs text-amber-400">
                          fastfood
                        </span>
                        {con.name}  
                        <span className="text-[10px] text-slate-400 font-sans font-normal">
                          ({con.amount.toLocaleString()}₫)
                        </span>
                      </span>
                    
                      <span className="font-bold font-mono text-amber-300">
                        x{con.quantity}
                      </span>
                    </div>
                  ))}
                </div>
              </div>
            )}

            {/* Total price */}
            <div className="flex items-center justify-between pt-3 border-t border-white/10 text-sm">
              <span className="font-bold text-slate-300">Tổng thanh toán:</span>
              <span className="font-mono font-bold text-lg text-secondary">
                {booking.totalAmount.toLocaleString()} VNĐ
              </span>
            </div>
          </div>
        </div>

        {/* Footer Actions */}
        <div className="flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-white/5 p-4 sm:p-6 bg-white/[0.01]">
          {/* Download PDF button (only for Confirmed / CheckedIn) */}
          {isPaid ? (
            <button
              type="button"
              onClick={handleDownloadPdf}
              disabled={isDownloading}
              className="w-full sm:w-auto inline-flex items-center justify-center gap-2 rounded-xl border border-white/10 bg-white/5 px-4 py-2.5 text-xs font-bold text-slate-200 hover:bg-white/10 transition-colors disabled:opacity-50"
            >
              <span className="material-symbols-outlined text-base">download</span>
              <span>{isDownloading ? "Đang xuất PDF..." : "Tải vé PDF"}</span>
            </button>
          ) : (
            <div />
          )}

          <div className="flex items-center gap-3 w-full sm:w-auto justify-end">
            {onCancel && booking.status === "Pending" && (
              <button
                type="button"
                onClick={() => onCancel(booking.bookingId)}
                className="rounded-xl border border-rose-500/30 bg-rose-500/10 px-4 py-2.5 text-xs font-bold text-rose-400 hover:bg-rose-500/20 transition-colors"
              >
                Hủy Đơn
              </button>
            )}

            <button
              type="button"
              onClick={onClose}
              className="rounded-xl border border-white/10 bg-white/5 px-4 py-2.5 text-xs font-bold text-slate-300 hover:bg-white/10 transition-colors"
            >
              Đóng
            </button>

            {/* Check-in button if Confirmed */}
            {booking.status === "Confirmed" && (
              <button
                type="button"
                onClick={handleConfirmCheckIn}
                disabled={isCheckingIn}
                className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-emerald-500 to-emerald-600 px-6 py-2.5 text-xs font-bold text-white shadow-lg shadow-emerald-500/25 hover:brightness-110 active:scale-95 transition-all disabled:opacity-50"
              >
                {isCheckingIn ? (
                  <>
                    <span className="material-symbols-outlined animate-spin text-base">
                      progress_activity
                    </span>
                    <span>Đang soát vé...</span>
                  </>
                ) : (
                  <>
                    <span className="material-symbols-outlined text-base">
                      qr_code_scanner
                    </span>
                    <span>Xác Nhận Soát Vé (Check-in)</span>
                  </>
                )}
              </button>
            )}

            {booking.status === "CheckedIn" && (
              <span className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-secondary/10 border border-secondary/20 text-xs font-bold text-secondary">
                <span className="material-symbols-outlined text-base">
                  check_circle
                </span>
                Đã Soát Vé
              </span>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};

export default AdminBookingDetailModal;

