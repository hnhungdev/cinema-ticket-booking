import React, { useState, useEffect } from "react";
import type {
  BookingStatus,
  ShowTimeCalendarModel,
  ShowtimeBookingHistoryItem,
  ShowtimeSeatItemDto,
  ShowtimeSeatSelectionData,
} from "../types/ShowTime";
import { getShowtimeSeatData } from "../apis/showtimeApi";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";

interface ShowtimeSeatMapModalProps {
  isOpen: boolean;
  onClose: () => void;
  showtime: ShowTimeCalendarModel | null;
}

export const ShowtimeSeatMapModal: React.FC<ShowtimeSeatMapModalProps> = ({
  isOpen,
  onClose,
  showtime,
}) => {
  const { error: toastError } = useToast();
  const [seatData, setSeatData] = useState<
    ShowtimeSeatSelectionData["showTime"] | null
  >(null);
  const [bookingHistory, setBookingHistory] = useState<
    ShowtimeBookingHistoryItem[]
  >([]);
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    if (!isOpen || !showtime) {
      setSeatData(null);
      setBookingHistory([]);
      return;
    }

    const fetchData = async () => {
      setIsLoading(true);
      try {
        const data = await getShowtimeSeatData(showtime.showtimeId);
        setSeatData(data.showTime);
        setBookingHistory(data.bookingHistory || []);
      } catch (err) {
        console.error("Failed to load showtime seat data:", err);
        toastError(
          getApiErrorMessage(
            err,
            "Không thể tải sơ đồ ghế suất chiếu. Vui lòng thử lại.",
          ),
        );
        setSeatData(null);
        setBookingHistory([]);
      } finally {
        setIsLoading(false);
      }
    };

    fetchData();
  }, [isOpen, showtime, toastError]);

  if (!isOpen || !showtime) return null;

  const rows = seatData?.rowCount || 8;
  const cols = seatData?.columnCount || 12;
  const seats = seatData?.seats || [];

  const seatLookup = new Map<string, ShowtimeSeatItemDto>();
  seats.forEach((s) => {
    seatLookup.set(`${s.row}-${s.column}`, s);
  });

  // Render class theo chuẩn màu từ Views/ShowTime/SeatSelection.cshtml & Views/Screen/Index.cshtml
  const getSeatStyle = (seat: ShowtimeSeatItemDto) => {
    const isSweetBox = seat.type === "SweetBox" || seat.colSpan === 2;
    const isVip = seat.type === "VIP";

    // 1. Base Type Classes
    const baseClass = isSweetBox
      ? "col-span-2 h-10 rounded-xl flex items-center justify-center text-xs font-bold bg-fuchsia-500/10 border border-fuchsia-300/40 text-fuchsia-200 shadow-[inset_0_0_8px_rgba(236,72,153,0.15)]"
      : isVip
        ? "w-10 h-10 rounded-xl flex items-center justify-center text-xs font-bold bg-amber-500/10 border border-amber-300/40 text-amber-200 shadow-[inset_0_0_8px_rgba(245,158,11,0.15)]"
        : "w-10 h-10 rounded-xl flex items-center justify-center text-xs font-bold bg-slate-800 border border-white/10 text-slate-300";

    // 2. Status Overrides
    if (seat.status === "Locked") {
      return `${baseClass} !bg-amber-400/30 !border-amber-300 !text-amber-100 shadow-[0_0_15px_rgba(252,211,77,0.5)] animate-pulse`;
    }

    if (seat.status === "Sold") {
      return `${baseClass} !bg-red-600/40 !border-red-400/60 !text-red-100 !cursor-not-allowed pointer-events-none line-through`;
    }

    if (seat.status === "Disabled") {
      return `${baseClass} !bg-slate-950/80 !border-2 !border-dashed !border-slate-600/50 !text-slate-600 !cursor-not-allowed pointer-events-none opacity-30`;
    }

    return baseClass;
  };

  // Render Status Badge cho bảng Lịch sử đặt vé
  const renderBookingStatusBadge = (status: BookingStatus) => {
    let label = status || "Không xác định";
    let statusClass =
      "bg-slate-800 text-slate-400 border-white/5 font-semibold";

    switch (status) {
      case "Pending":
        label = "Chờ thanh toán";
        statusClass = "bg-yellow-500/10 text-yellow-400 border-yellow-500/30 font-semibold";
        break;
      case "Confirmed":
        label = "Đã xác nhận";
        statusClass = "bg-secondary/10 text-secondary border-secondary/30 font-bold";
        break;
      case "CheckedIn":
        label = "Đã Check-in";
        statusClass = "bg-emerald-500/10 text-emerald-400 border-emerald-500/30 font-bold";
        break;
      case "Cancelled":
        label = "Đã hủy";
        statusClass = "bg-red-500/10 text-red-400 border-red-500/30 font-semibold";
        break;
      case "Expired":
        label = "Đã hết hạn";
        statusClass = "bg-slate-500/10 text-slate-300 border-slate-500/30 font-semibold";
        break;
    }

    return (
      <span className={`px-2.5 py-1 rounded-lg border text-[11px] ${statusClass}`}>
        {label}
      </span>
    );
  };

  const formatCurrency = (val: number) =>
    new Intl.NumberFormat("vi-VN", {
      style: "currency",
      currency: "VND",
    }).format(val);

  return (
    <div className="fixed inset-0 z-50 flex flex-col bg-[#0b0e14] overflow-hidden">
      {/* Top Header */}
      <div className="flex h-16 items-center justify-between border-b border-white/5 bg-[#0e121a] px-6 lg:px-8 flex-shrink-0">
        <div className="flex items-center gap-3">
          <span className="w-3 h-3 rounded-full bg-secondary shadow-[0_0_10px_#00f4fe]" />
          <div>
            <h3 className="font-headline font-bold text-lg text-on-surface flex items-center gap-2">
              <span>Sơ đồ ghế & Lịch sử đặt vé:</span>
              <span className="text-secondary">{showtime.movieName}</span>
            </h3>
            <p className="text-[11px] text-slate-400">
              {showtime.cinemaName} • Phòng {showtime.screenCode} •{" "}
              {new Date(showtime.startAt).toLocaleString("vi-VN")}
            </p>
          </div>
        </div>

        <button
          type="button"
          onClick={onClose}
          className="flex h-9 w-9 items-center justify-center rounded-xl bg-white/5 text-slate-400 hover:bg-white/10 hover:text-white transition-colors"
        >
          <span className="material-symbols-outlined text-2xl">close</span>
        </button>
      </div>

      {/* Main Content Area (Cuộn toàn trang mượt mà) */}
      <div className="flex-1 overflow-y-auto p-6 lg:p-8 space-y-8 scrollbar-thin scrollbar-thumb-white/10">
        <div className="mx-auto max-w-6xl space-y-8">
          {/* 1. Sơ đồ ghế (Seat Map Canvas) */}
          <div className="rounded-3xl border border-white/5 bg-[#161a21] p-6 lg:p-8 shadow-2xl flex flex-col items-center">
            {/* Screen Banner */}
            <div className="relative flex h-12 w-full max-w-xl mx-auto shrink-0 items-center justify-center overflow-hidden rounded-t-[50%] border-t-4 border-secondary bg-gradient-to-t from-transparent to-secondary/10 shadow-[0_-15px_30px_rgba(0,244,254,0.2)] mb-12">
              <span className="mt-2 font-headline text-xs uppercase tracking-[0.3em] text-secondary font-bold">
                MÀN HÌNH CHIẾU
              </span>
            </div>

            {/* Grid Container */}
            <div className="w-full flex items-center justify-center p-6 overflow-auto bg-[#0b0e14]/60 rounded-3xl border border-white/5 min-h-[440px] shadow-inner">
              {isLoading ? (
                <div className="flex flex-col items-center justify-center gap-2 text-slate-400 py-16">
                  <span className="material-symbols-outlined animate-spin text-2xl text-secondary">
                    progress_activity
                  </span>
                  <span className="text-xs">Đang tải sơ đồ ghế...</span>
                </div>
              ) : (
                <div
                  className="grid gap-2.5 select-none p-4"
                  style={{ gridTemplateColumns: `repeat(${cols + 2}, 40px)` }}
                >
                  {/* Top Column Labels */}
                  <div className="w-10 h-10 flex items-center justify-center text-xs font-bold text-slate-600 font-mono" />
                  {Array.from({ length: cols }, (_, i) => (
                    <div
                      key={`col-${i + 1}`}
                      className="w-10 h-10 flex items-center justify-center text-xs font-bold text-slate-400 font-mono"
                    >
                      {i + 1}
                    </div>
                  ))}
                  <div className="w-10 h-10 flex items-center justify-center text-xs font-bold text-slate-600 font-mono" />

                  {/* Rows */}
                  {Array.from({ length: rows }, (_, rIdx) => {
                    const r = rIdx + 1;
                    const rowLetter = String.fromCharCode(64 + r);
                    const elements: React.ReactNode[] = [];

                    // Left Label
                    elements.push(
                      <div
                        key={`lbl-l-${r}`}
                        className="w-10 h-10 flex items-center justify-center text-sm font-bold text-slate-400 font-mono"
                      >
                        {rowLetter}
                      </div>,
                    );

                    for (let c = 1; c <= cols; c++) {
                      const seat = seatLookup.get(`${r}-${c}`);
                      if (!seat) {
                        elements.push(
                          <div key={`empty-${r}-${c}`} className="w-10 h-10" />,
                        );
                        continue;
                      }

                      elements.push(
                        <div
                          key={seat.id}
                          title={`Ghế ${seat.code} (${seat.type}) - ${seat.status}`}
                          className={getSeatStyle(seat)}
                        >
                          {seat.code}
                        </div>,
                      );

                      if (seat.colSpan === 2) {
                        c += 1;
                      }
                    }

                    // Right Label
                    elements.push(
                      <div
                        key={`lbl-r-${r}`}
                        className="w-10 h-10 flex items-center justify-center text-sm font-bold text-slate-400 font-mono"
                      >
                        {rowLetter}
                      </div>,
                    );

                    return elements;
                  })}
                </div>
              )}
            </div>

            {/* Chú thích màu sắc (Legend Mapping) */}
            <div className="w-full border-t border-white/5 pt-6 mt-6">
              <div className="flex flex-wrap items-center justify-center gap-3 text-xs">
                {/* Regular */}
                <div className="flex items-center gap-2.5 px-3.5 py-2 rounded-xl bg-white/[0.02] border border-white/5">
                  <span className="w-4 h-4 rounded-md bg-slate-800 border border-white/10" />
                  <span className="text-slate-300 font-medium">
                    Thường (Regular)
                  </span>
                </div>

                {/* VIP */}
                <div className="flex items-center gap-2.5 px-3.5 py-2 rounded-xl bg-white/[0.02] border border-white/5">
                  <span className="w-4 h-4 rounded-md bg-amber-500/20 border border-amber-300/50 shadow-[0_0_8px_rgba(245,158,11,0.2)]" />
                  <span className="text-amber-300 font-medium">VIP</span>
                </div>

                {/* Sweetbox */}
                <div className="flex items-center gap-2.5 px-3.5 py-2 rounded-xl bg-white/[0.02] border border-white/5">
                  <span className="w-6 h-4 rounded-md bg-fuchsia-500/20 border border-fuchsia-300/50 shadow-[0_0_8px_rgba(236,72,153,0.2)]" />
                  <span className="text-fuchsia-300 font-medium">Sweetbox</span>
                </div>

                {/* Locked / Đang giữ */}
                <div className="flex items-center gap-2.5 px-3.5 py-2 rounded-xl bg-white/[0.02] border border-white/5">
                  <span className="w-4 h-4 rounded-md bg-amber-400/30 border border-amber-300 shadow-[0_0_10px_rgba(252,211,77,0.4)] animate-pulse" />
                  <span className="text-amber-200 font-medium">Đang giữ</span>
                </div>

                {/* Sold / Đã bán */}
                <div className="flex items-center gap-2.5 px-3.5 py-2 rounded-xl bg-white/[0.02] border border-white/5">
                  <span className="w-4 h-4 rounded-md bg-red-600/40 border border-red-500/40 text-red-300 font-bold text-[10px] flex items-center justify-center">
                    ✕
                  </span>
                  <span className="text-red-300 font-medium">Đã bán</span>
                </div>

                {/* Disabled / Không khả dụng */}
                <div className="flex items-center gap-2.5 px-3.5 py-2 rounded-xl bg-white/[0.02] border border-white/5 opacity-60">
                  <span className="w-4 h-4 rounded-md bg-slate-950 border border-dashed border-slate-600/50" />
                  <span className="text-slate-400 font-medium">
                    Không khả dụng
                  </span>
                </div>
              </div>
            </div>
          </div>

          {/* 2. Lịch sử đặt vé (Booking History Trail Logs) */}
          <div className="rounded-3xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
            <div className="px-8 py-5 border-b border-white/5 flex items-center justify-between">
              <h3 className="font-headline font-bold text-lg text-on-surface flex items-center gap-2.5">
                <span className="material-symbols-outlined text-secondary text-xl">
                  history
                </span>
                <span>Lịch sử đặt vé của suất chiếu</span>
              </h3>
              <span className="text-xs text-on-surface-variant font-mono">
                {bookingHistory.length} giao dịch
              </span>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse min-w-[750px]">
                <thead className="bg-white/[0.02] border-b border-white/5 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                  <tr>
                    <th className="px-6 py-4">Mã Đặt Vé</th>
                    <th className="px-6 py-4">Khách Hàng</th>
                    <th className="px-6 py-4">Email</th>
                    <th className="px-6 py-4">Ghế</th>
                    <th className="px-6 py-4">Tổng Tiền</th>
                    <th className="px-6 py-4">Trạng Thái</th>
                    <th className="px-6 py-4 text-right">Ngày Tạo</th>
                  </tr>
                </thead>

                <tbody className="divide-y divide-white/5 text-xs text-slate-300">
                  {bookingHistory.length === 0 ? (
                    <tr>
                      <td
                        colSpan={7}
                        className="px-6 py-10 text-center text-slate-500"
                      >
                        Chưa có giao dịch đặt vé nào cho suất chiếu này.
                      </td>
                    </tr>
                  ) : (
                    bookingHistory.map((item) => (
                      <tr
                        key={item.bookingId}
                        className="hover:bg-white/[0.02] transition-colors"
                      >
                        {/* Booking ID */}
                        <td className="px-6 py-4 font-mono font-bold text-slate-300 text-xs">
                          {item.bookingId.split("-")[0]}...
                        </td>

                        {/* Customer */}
                        <td className="px-6 py-4 font-medium text-slate-100">
                          {item.customerName}
                        </td>

                        {/* Email */}
                        <td className="px-6 py-4 text-slate-400 font-mono text-[11px]">
                          {item.email || "N/A"}
                        </td>

                        {/* Seats */}
                        <td className="px-6 py-4">
                          <span className="font-bold text-secondary font-mono text-xs">
                            {item.seatCodes.join(", ")}
                          </span>
                        </td>

                        {/* Final Amount */}
                        <td className="px-6 py-4 font-bold text-secondary font-mono">
                          {formatCurrency(item.finalAmount)}
                        </td>

                        {/* Status */}
                        <td className="px-6 py-4">
                          {renderBookingStatusBadge(item.status)}
                        </td>

                        {/* Created Date */}
                        <td className="px-6 py-4 text-right text-slate-400 font-mono text-[11px]">
                          {new Date(item.createdAt).toLocaleString("vi-VN")}
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};
