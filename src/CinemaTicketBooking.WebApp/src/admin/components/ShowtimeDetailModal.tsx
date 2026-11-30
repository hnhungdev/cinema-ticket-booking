import React, { useState } from "react";
import type { ShowTimeCalendarModel } from "../types/ShowTime";

interface ShowtimeDetailModalProps {
  isOpen: boolean;
  onClose: () => void;
  showtime: ShowTimeCalendarModel | null;
  onViewSeats: (showtime: ShowTimeCalendarModel) => void;
  onCancelShowtime: (showtimeId: string) => Promise<void>;
}

export const ShowtimeDetailModal: React.FC<ShowtimeDetailModalProps> = ({
  isOpen,
  onClose,
  showtime,
  onViewSeats,
  onCancelShowtime,
}) => {
  const [isCanceling, setIsCanceling] = useState(false);

  if (!isOpen || !showtime) return null;

  const startAt = new Date(showtime.startAt);
  const endAt = showtime.endAt
    ? new Date(showtime.endAt)
    : new Date(startAt.getTime() + 120 * 60000);

  const formatTime = (d: Date) =>
    `${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(
      2,
      "0",
    )}`;
  const formatDate = (d: Date) =>
    `${String(d.getDate()).padStart(2, "0")}/${String(
      d.getMonth() + 1,
    ).padStart(2, "0")}/${d.getFullYear()}`;

  const screenTypeLabel =
    showtime.screenType === 2
      ? "IMAX Laser"
      : showtime.screenType === 1
        ? "3D Laser"
        : "2D Digital";

  const isFuture = startAt > new Date();

  const handleCancel = async () => {
    if (
      !window.confirm(
        `Bạn có chắc chắn muốn hủy suất chiếu phim "${showtime.movieName}" lúc ${formatTime(
          startAt,
        )} không?`,
      )
    ) {
      return;
    }

    try {
      setIsCanceling(true);
      await onCancelShowtime(showtime.showtimeId);
      onClose();
    } catch {
      // handled in caller
    } finally {
      setIsCanceling(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm">
      <div className="relative w-full max-w-md rounded-3xl border border-white/10 bg-[#161a21] p-6 lg:p-8 shadow-2xl overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-white/5 pb-4 mb-5">
          <div className="flex items-center gap-3">
            <span className="w-3 h-3 rounded-full bg-secondary shadow-[0_0_10px_#00f4fe]" />
            <h3 className="font-headline font-bold text-xl text-on-surface">
              Thông tin suất chiếu
            </h3>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="flex h-8 w-8 items-center justify-center rounded-lg text-slate-400 hover:bg-white/5 hover:text-white"
          >
            <span className="material-symbols-outlined text-xl">close</span>
          </button>
        </div>

        {/* Details list */}
        <div className="space-y-3.5 my-6 text-xs text-slate-300">
          <div className="flex justify-between items-center border-b border-white/5 pb-2.5">
            <span className="text-slate-400 font-semibold uppercase tracking-wider text-[10px]">
              Tên phim
            </span>
            <span className="font-headline font-bold text-secondary text-sm truncate max-w-[220px]">
              {showtime.movieName}
            </span>
          </div>

          <div className="flex justify-between items-center border-b border-white/5 pb-2.5">
            <span className="text-slate-400 font-semibold uppercase tracking-wider text-[10px]">
              Cụm rạp
            </span>
            <span className="font-medium text-on-surface">
              {showtime.cinemaName}
            </span>
          </div>

          <div className="flex justify-between items-center border-b border-white/5 pb-2.5">
            <span className="text-slate-400 font-semibold uppercase tracking-wider text-[10px]">
              Phòng chiếu
            </span>
            <span className="font-medium text-on-surface">
              {showtime.screenCode}
            </span>
          </div>

          <div className="flex justify-between items-center border-b border-white/5 pb-2.5">
            <span className="text-slate-400 font-semibold uppercase tracking-wider text-[10px]">
              Định dạng
            </span>
            <span className="font-bold text-primary">{screenTypeLabel}</span>
          </div>

          <div className="flex justify-between items-center border-b border-white/5 pb-2.5">
            <span className="text-slate-400 font-semibold uppercase tracking-wider text-[10px]">
              Thời gian chiếu
            </span>
            <span className="font-mono text-slate-200">
              {formatTime(startAt)} — {formatTime(endAt)} ({formatDate(startAt)})
            </span>
          </div>
        </div>

        {/* Buttons */}
        <div className="flex flex-col gap-2.5 pt-4 border-t border-white/5">
          <button
            type="button"
            onClick={() => {
              onClose();
              onViewSeats(showtime);
            }}
            className="w-full py-3 px-5 rounded-xl bg-gradient-to-r from-primary to-primary-container text-center text-on-primary text-xs font-bold shadow-lg shadow-primary/20 hover:brightness-110 active:scale-95 transition-all flex items-center justify-center gap-2"
          >
            <span className="material-symbols-outlined text-base">
              event_seat
            </span>
            <span>Xem tình trạng ghế của suất chiếu</span>
          </button>

          <div className="flex items-center justify-end gap-3 mt-1">
            <button
              type="button"
              onClick={onClose}
              className="py-2.5 px-5 rounded-xl bg-white/5 text-slate-300 hover:bg-white/10 text-xs font-bold transition-all"
            >
              Đóng
            </button>

            {isFuture && (
              <button
                type="button"
                disabled={isCanceling}
                onClick={handleCancel}
                className="py-2.5 px-5 rounded-xl bg-red-500/10 text-red-400 hover:bg-red-500/20 text-xs font-bold border border-red-500/20 shadow-sm transition-all flex items-center gap-1.5"
              >
                {isCanceling && (
                  <span className="material-symbols-outlined animate-spin text-sm">
                    progress_activity
                  </span>
                )}
                <span>Hủy suất chiếu</span>
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
