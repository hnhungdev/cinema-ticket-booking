import React, { useState, useEffect } from "react";
import type { ScreenDetailDto, ScreenSeatDto } from "../types/Screen";
import {
  activateScreenSeat,
  deactivateScreenSeat,
  getScreenById,
} from "../apis/screenApi";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";

interface ScreenSeatMaintenanceModalProps {
  isOpen: boolean;
  onClose: () => void;
  screenId: string | null;
  screenCode?: string;
  onSeatsUpdated?: () => void;
}

export const ScreenSeatMaintenanceModal: React.FC<
  ScreenSeatMaintenanceModalProps
> = ({ isOpen, onClose, screenId, screenCode, onSeatsUpdated }) => {
  const { success, error: toastError } = useToast();

  const [screenDetail, setScreenDetail] = useState<ScreenDetailDto | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [loadAttempt, setLoadAttempt] = useState(0);
  const [togglingSeatId, setTogglingSeatId] = useState<string | null>(null);

  useEffect(() => {
    if (!isOpen || !screenId) {
      setScreenDetail(null);
      setLoadError(null);
      setIsLoading(false);
      return;
    }

    let cancelled = false;

    const fetchDetail = async () => {
      setIsLoading(true);
      setScreenDetail(null);
      setLoadError(null);

      try {
        const detail = await getScreenById(screenId);
        if (!cancelled) {
          setScreenDetail(detail);
        }
      } catch (err) {
        if (!cancelled) {
          console.error("Lỗi khi tải thông tin phòng chiếu:", err);
          setLoadError(
            getApiErrorMessage(err, "Không thể tải thông tin phòng chiếu."),
          );
        }
      } finally {
        if (!cancelled) {
          setIsLoading(false);
        }
      }
    };

    void fetchDetail();

    return () => {
      cancelled = true;
    };
  }, [isOpen, screenId, loadAttempt]);

  const handleToggleSeat = async (seat: ScreenSeatDto) => {
    if (!screenId || togglingSeatId) return;

    const newActive = !seat.isActive;
    setTogglingSeatId(seat.id);

    try {
      if (newActive) {
        await activateScreenSeat(screenId, seat.id);
        success(`Đã kích hoạt mở bán ghế ${seat.code}`);
      } else {
        await deactivateScreenSeat(screenId, seat.id);
        success(`Đã chuyển ghế ${seat.code} sang trạng thái bảo trì`);
      }

      // Cập nhật state nội bộ
      setScreenDetail((prev) => {
        if (!prev) return prev;
        return {
          ...prev,
          seats: prev.seats.map((s) =>
            s.id === seat.id ? { ...s, isActive: newActive } : s,
          ),
        };
      });

      onSeatsUpdated?.();
    } catch (err) {
      console.error("Lỗi khi đổi trạng thái ghế:", err);
      toastError(
        getApiErrorMessage(
          err,
          "Không thể cập nhật trạng thái ghế. Vui lòng thử lại.",
        ),
      );
    } finally {
      setTogglingSeatId(null);
    }
  };

  if (!isOpen) return null;

  const rows = screenDetail?.rowCount || 8;
  const cols = screenDetail?.columnCount || 12;
  const seats = screenDetail?.seats || [];

  // Tạo bảng tra cứu ghế theo tọa độ row-col
  const seatLookup = new Map<string, ScreenSeatDto>();
  seats.forEach((s) => {
    seatLookup.set(`${s.row}-${s.column}`, s);
  });

  const activeSeats = seats.filter((s) => s.isActive).length;

  return (
    <div className="fixed inset-0 z-50 flex flex-col bg-[#0b0e14] overflow-hidden">
      {/* Header */}
      <div className="flex h-16 items-center justify-between border-b border-white/5 bg-[#0e121a] px-8 flex-shrink-0">
        <div className="flex items-center gap-3">
          <span className="w-3 h-3 rounded-full bg-secondary shadow-[0_0_10px_#00f4fe]" />
          <h3 className="font-headline font-bold text-xl text-on-surface">
            Sơ đồ ghế & Bảo trì:{" "}
            <span className="text-secondary">
              Phòng {screenCode || screenDetail?.code}
            </span>
          </h3>
        </div>

        <button
          type="button"
          onClick={onClose}
          className="flex h-9 w-9 items-center justify-center rounded-xl bg-white/5 text-slate-400 hover:bg-white/10 hover:text-white transition-colors"
        >
          <span className="material-symbols-outlined text-2xl">close</span>
        </button>
      </div>

      {/* Main Body */}
      <div className="flex-1 overflow-y-auto p-6 lg:p-8 grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Left Side: Legend & Instructions */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-6 shadow-2xl self-start space-y-6">
          <div>
            <div className="flex items-center gap-2 border-b border-white/5 pb-3 mb-3">
              <span className="material-symbols-outlined text-secondary text-base">
                info
              </span>
              <h4 className="text-xs font-bold uppercase tracking-wider text-slate-200">
                Hướng dẫn thao tác
              </h4>
            </div>

            <div className="rounded-xl border border-amber-500/20 bg-amber-500/10 p-4 space-y-2">
              <p className="text-xs font-semibold text-amber-300 flex items-center gap-1.5">
                <span className="material-symbols-outlined text-base">
                  touch_app
                </span>
                Click trực tiếp vào từng ghế
              </p>
              <p className="text-[11px] leading-relaxed text-slate-300">
                Bấm vào ghế để chuyển sang{" "}
                <strong className="text-red-400 font-semibold">
                  Vô hiệu hóa (Khóa bán khi hỏng / bảo trì)
                </strong>{" "}
                hoặc bấm lần nữa để{" "}
                <strong className="text-emerald-400 font-semibold">
                  Mở bán trở lại
                </strong>
                .
              </p>
              <p className="text-[11px] leading-relaxed text-slate-400">
                Thay đổi áp dụng cho showtime được tạo sau đó. Các showtime đã
                tạo trước đó giữ nguyên trạng thái ghế.
              </p>
            </div>
          </div>

          {/* Seat Type Legends */}
          <div>
            <div className="flex items-center gap-2 border-b border-white/5 pb-3 mb-3">
              <span className="material-symbols-outlined text-secondary text-base">
                category
              </span>
              <h4 className="text-xs font-bold uppercase tracking-wider text-slate-200">
                Chú thích ghế
              </h4>
            </div>

            <div className="space-y-2 text-xs text-slate-300">
              <div className="flex items-center justify-between p-2.5 rounded-xl bg-white/[0.02] border border-white/5">
                <div className="flex items-center gap-3">
                  <span className="w-7 h-7 rounded-lg bg-slate-800 border border-white/10 flex items-center justify-center text-[10px] text-slate-300 font-bold">
                    A1
                  </span>
                  <span>Ghế thường</span>
                </div>
                <span className="text-[10px] text-slate-500 uppercase font-mono">
                  Regular
                </span>
              </div>

              <div className="flex items-center justify-between p-2.5 rounded-xl bg-white/[0.02] border border-white/5">
                <div className="flex items-center gap-3">
                  <span className="w-7 h-7 rounded-lg bg-amber-500/10 border border-amber-300/40 flex items-center justify-center text-[10px] text-amber-200 font-bold">
                    V1
                  </span>
                  <span>Ghế VIP</span>
                </div>
                <span className="text-[10px] text-amber-400/80 uppercase font-mono">
                  VIP
                </span>
              </div>

              <div className="flex items-center justify-between p-2.5 rounded-xl bg-white/[0.02] border border-white/5">
                <div className="flex items-center gap-3">
                  <span className="w-10 h-7 rounded-lg bg-fuchsia-500/10 border border-fuchsia-300/40 flex items-center justify-center text-[10px] text-fuchsia-200 font-bold">
                    S1-S2
                  </span>
                  <span>Ghế Sweetbox</span>
                </div>
                <span className="text-[10px] text-fuchsia-400/80 uppercase font-mono">
                  Couple
                </span>
              </div>

              <div className="flex items-center justify-between p-2.5 rounded-xl bg-white/[0.02] border border-white/5">
                <div className="flex items-center gap-3">
                  <span className="w-7 h-7 rounded-lg bg-slate-800 border border-white/10 opacity-30 line-through flex items-center justify-center text-[10px] text-slate-300 font-bold">
                    B4
                  </span>
                  <span className="text-red-400 font-medium">Ghế vô hiệu hóa</span>
                </div>
                <span className="text-[10px] text-red-400 uppercase font-mono">
                  Inactive
                </span>
              </div>
            </div>
          </div>

          {/* Quick Stats */}
          <div className="rounded-xl bg-surface-container p-4 border border-white/5 space-y-2 text-xs">
            <div className="flex justify-between">
              <span className="text-slate-400">Khả dụng mở bán:</span>
              <strong className="text-emerald-400 font-mono">
                {activeSeats} ghế
              </strong>
            </div>
            <div className="flex justify-between">
              <span className="text-slate-400">Đang bảo trì / khóa:</span>
              <strong className="text-red-400 font-mono">
                {seats.length - activeSeats} ghế
              </strong>
            </div>
            <div className="flex justify-between border-t border-white/5 pt-2">
              <span className="text-slate-400">Tổng ghế phòng:</span>
              <strong className="text-white font-mono">{seats.length} ghế</strong>
            </div>
          </div>

          <button
            type="button"
            onClick={onClose}
            className="w-full h-10 rounded-xl bg-white/5 hover:bg-white/10 text-slate-300 text-xs font-bold transition-all"
          >
            Đóng bảng bảo trì
          </button>
        </div>

        {/* Right Side: Seat Viewport */}
        <div className="lg:col-span-2 flex flex-col rounded-2xl border border-white/5 bg-[#161a21] p-6 lg:p-8 shadow-2xl justify-between min-h-[550px]">
          <div>
            {/* Screen Banner */}
            <div className="relative flex h-12 w-full max-w-xl mx-auto shrink-0 items-center justify-center overflow-hidden rounded-t-[50%] border-t-4 border-secondary bg-gradient-to-t from-transparent to-secondary/10 shadow-[0_-15px_30px_rgba(0,244,254,0.2)] mb-10">
              <span className="mt-2 font-headline text-xs uppercase tracking-[0.3em] text-secondary font-bold">
                MÀN HÌNH CHIẾU
              </span>
            </div>

            {/* Grid Container */}
            <div className="flex items-center justify-center p-6 overflow-auto bg-[#0b0e14]/70 rounded-2xl border border-white/5 min-h-[440px] max-h-[65vh]">
              {isLoading ? (
                <div className="flex flex-col items-center justify-center gap-2 text-slate-400 py-12">
                  <span className="material-symbols-outlined animate-spin text-2xl text-secondary">
                    progress_activity
                  </span>
                  <span className="text-xs">Đang tải sơ đồ phòng chiếu...</span>
                </div>
              ) : loadError ? (
                <div className="flex flex-col items-center gap-3 py-12 text-center">
                  <span className="material-symbols-outlined text-3xl text-red-400">
                    error
                  </span>
                  <p className="max-w-md text-sm text-red-300">{loadError}</p>
                  <button
                    type="button"
                    onClick={() => setLoadAttempt((attempt) => attempt + 1)}
                    className="rounded-lg bg-white/10 px-4 py-2 text-xs font-bold text-white transition-colors hover:bg-white/15"
                  >
                    Thử tải lại
                  </button>
                </div>
              ) : !screenDetail ? (
                <p className="py-12 text-center text-sm text-slate-400">
                  Không có dữ liệu phòng chiếu để hiển thị.
                </p>
              ) : seats.length === 0 ? (
                <p className="py-12 text-center text-sm text-slate-400">
                  Phòng chiếu chưa có ghế.
                </p>
              ) : (
                <div
                  className="grid gap-2 select-none p-4"
                  style={{
                    gridTemplateColumns: `repeat(${cols + 2}, 40px)`,
                  }}
                >
                  {/* Top Column Labels */}
                  <div className="w-10 h-10 flex items-center justify-center text-xs font-bold text-slate-600 font-mono" />
                  {Array.from({ length: cols }, (_, i) => (
                    <div
                      key={`h-${i + 1}`}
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
                    const rowElements: React.ReactNode[] = [];

                    // Left Label
                    rowElements.push(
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
                        rowElements.push(
                          <div
                            key={`empty-${r}-${c}`}
                            className="w-10 h-10"
                          />,
                        );
                        continue;
                      }

                      const isSweetBox =
                        seat.type === "SweetBox" || seat.colSpan === 2;
                      const isVip = seat.type === "VIP";

                      let colorClass =
                        "bg-slate-800 text-slate-300 border-white/10 hover:border-slate-400";
                      if (isVip) {
                        colorClass =
                          "bg-amber-500/10 text-amber-300 border-amber-300/40 hover:bg-amber-500/20";
                      } else if (isSweetBox) {
                        colorClass =
                          "bg-fuchsia-500/10 text-fuchsia-200 border-fuchsia-300/40 hover:bg-fuchsia-500/20";
                      }

                      const disabledStyle = !seat.isActive
                        ? "opacity-30 line-through grayscale border-red-500/40"
                        : "";

                      rowElements.push(
                        <button
                          key={seat.id}
                          type="button"
                          onClick={() => handleToggleSeat(seat)}
                          disabled={togglingSeatId !== null}
                          title={`Ghế ${seat.code} (${seat.type}) - ${
                            seat.isActive ? "Đang mở bán" : "Đang bảo trì"
                          }`}
                          className={`h-10 rounded-xl font-bold text-[10px] flex items-center justify-center border transition-all cursor-pointer shadow-sm ${
                            isSweetBox ? "col-span-2 px-2" : "w-10"
                          } ${colorClass} ${disabledStyle} disabled:cursor-not-allowed disabled:opacity-50`}
                        >
                          {seat.code}
                        </button>,
                      );

                      if (seat.colSpan === 2) {
                        c += 1;
                      }
                    }

                    // Right Label
                    rowElements.push(
                      <div
                        key={`lbl-r-${r}`}
                        className="w-10 h-10 flex items-center justify-center text-sm font-bold text-slate-400 font-mono"
                      >
                        {rowLetter}
                      </div>,
                    );

                    return rowElements;
                  })}
                </div>
              )}
            </div>
          </div>

          <div className="pt-4 border-t border-white/5 text-center text-xs text-slate-500">
            Click vào ghế để kích hoạt hoặc tạm dừng bán vé khi bảo trì
          </div>
        </div>
      </div>
    </div>
  );
};
