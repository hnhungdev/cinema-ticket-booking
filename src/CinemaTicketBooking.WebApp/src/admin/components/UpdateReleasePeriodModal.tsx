import React, { useState, useEffect } from "react";
import type { MovieDto, UpdateReleasePeriodDto } from "../types/Movie";
import { useToast } from "../../shared/contexts/ToastContext";

interface UpdateReleasePeriodModalProps {
  isOpen: boolean;
  onClose: () => void;
  movie: MovieDto | null;
  onSubmit: (id: string, data: UpdateReleasePeriodDto) => Promise<void>;
}

export const UpdateReleasePeriodModal: React.FC<
  UpdateReleasePeriodModalProps
> = ({ isOpen, onClose, movie, onSubmit }) => {
  const { error: toastError } = useToast();
  const [releaseDate, setReleaseDate] = useState("");
  const [endDate, setEndDate] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (movie) {
      setReleaseDate(
        movie.releaseDate
          ? new Date(movie.releaseDate).toISOString().split("T")[0]
          : "",
      );
      setEndDate(
        movie.endDate
          ? new Date(movie.endDate).toISOString().split("T")[0]
          : "",
      );
    }
  }, [movie, isOpen]);

  if (!isOpen || !movie) return null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!releaseDate) {
      toastError("Vui lòng chọn ngày khởi chiếu.");
      return;
    }

    if (endDate && new Date(endDate) < new Date(releaseDate)) {
      toastError("Ngày kết thúc không thể sớm hơn ngày khởi chiếu.");
      return;
    }

    try {
      setIsSubmitting(true);
      await onSubmit(movie.id, {
        releaseDate,
        endDate: endDate ? endDate : null,
      });
      onClose();
    } catch {
      // Error handled in caller
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm">
      <div className="relative w-full max-w-md rounded-2xl border border-white/10 bg-[#161a21] p-6 shadow-2xl">
        <div className="flex items-center justify-between border-b border-white/5 pb-4">
          <div className="flex items-center gap-3">
            <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-secondary/20 text-secondary">
              <span className="material-symbols-outlined text-lg">
                calendar_clock
              </span>
            </span>
            <div>
              <h3 className="font-headline text-base font-bold text-on-surface">
                Cập nhật lịch chiếu
              </h3>
              <p className="text-xs text-on-surface-variant truncate max-w-[240px]">
                {movie.name}
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="text-slate-400 hover:text-white"
          >
            <span className="material-symbols-outlined text-xl">close</span>
          </button>
        </div>

        <form onSubmit={handleSubmit} className="space-y-4 pt-4">
          <div className="space-y-1.5">
            <label className="text-xs font-semibold text-slate-300">
              Ngày khởi chiếu <span className="text-red-400">*</span>
            </label>
            <input
              type="date"
              required
              value={releaseDate}
              onChange={(e) => setReleaseDate(e.target.value)}
              className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-secondary focus:outline-none focus:ring-1 focus:ring-secondary"
            />
          </div>

          <div className="space-y-1.5">
            <label className="text-xs font-semibold text-slate-300">
              Ngày kết thúc dự kiến (Tùy chọn)
            </label>
            <input
              type="date"
              value={endDate}
              onChange={(e) => setEndDate(e.target.value)}
              className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-secondary focus:outline-none focus:ring-1 focus:ring-secondary"
            />
            <p className="text-[10px] text-on-surface-variant">
              Để trống nếu chưa xác định ngày ngừng chiếu.
            </p>
          </div>

          <div className="flex items-center justify-end gap-3 pt-4 border-t border-white/5">
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="rounded-xl border border-white/10 px-4 py-2 text-xs font-semibold text-slate-300 hover:bg-white/5"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="rounded-xl bg-secondary px-5 py-2 text-xs font-bold text-[#00373a] shadow-lg shadow-secondary/20 hover:brightness-110 active:scale-95 transition-all flex items-center gap-2"
            >
              {isSubmitting && (
                <span className="material-symbols-outlined animate-spin text-sm">
                  progress_activity
                </span>
              )}
              <span>Lưu thời gian</span>
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
