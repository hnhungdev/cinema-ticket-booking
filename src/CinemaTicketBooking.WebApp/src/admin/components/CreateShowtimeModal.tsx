import React, { useState } from "react";
import type {
  CreateShowTimeDto,
  ShowtimeMasterData,
} from "../types/ShowTime";
import { useToast } from "../../shared/contexts/ToastContext";

interface CreateShowtimeModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSubmit: (data: CreateShowTimeDto) => Promise<void>;
  masterData: ShowtimeMasterData;
  defaultDate?: string;
}

export const CreateShowtimeModal: React.FC<CreateShowtimeModalProps> = ({
  isOpen,
  onClose,
  onSubmit,
  masterData,
  defaultDate,
}) => {
  const { error: toastError } = useToast();

  const [movieId, setMovieId] = useState("");
  const [screenId, setScreenId] = useState("");
  const [startAt, setStartAt] = useState(() => {
    const d = defaultDate ? new Date(defaultDate) : new Date();
    d.setHours(9, 0, 0, 0);
    // Format YYYY-MM-DDTHH:mm
    const year = d.getFullYear();
    const month = String(d.getMonth() + 1).padStart(2, "0");
    const day = String(d.getDate()).padStart(2, "0");
    const hours = String(d.getHours()).padStart(2, "0");
    const mins = String(d.getMinutes()).padStart(2, "0");
    return `${year}-${month}-${day}T${hours}:${mins}`;
  });

  const [isSubmitting, setIsSubmitting] = useState(false);

  if (!isOpen) return null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!movieId) {
      toastError("Vui lòng chọn phim.");
      return;
    }

    if (!screenId) {
      toastError("Vui lòng chọn phòng chiếu.");
      return;
    }

    if (!startAt) {
      toastError("Vui lòng chọn thời gian bắt đầu.");
      return;
    }

    try {
      setIsSubmitting(true);
      await onSubmit({
        movieId,
        screenId,
        startAt: new Date(startAt).toISOString(),
      });
      onClose();
    } catch {
      // error handled in caller
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm overflow-y-auto">
      <div className="relative w-full max-w-lg rounded-3xl border border-white/10 bg-[#161a21] p-6 lg:p-8 shadow-2xl overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-white/5 pb-4 mb-6">
          <div className="flex items-center gap-3">
            <span className="w-3 h-3 rounded-full bg-secondary shadow-[0_0_10px_#00f4fe]" />
            <div>
              <h3 className="font-headline font-bold text-xl text-on-surface">
                Lên lịch suất chiếu mới
              </h3>
              <p className="text-xs text-on-surface-variant">
                Chỉ định phim, phòng chiếu và mốc thời gian phát sóng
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

        {/* Form */}
        <form onSubmit={handleSubmit} className="space-y-5 text-xs">
          {/* Movie Select */}
          <div className="space-y-1.5">
            <label className="font-semibold text-slate-300">
              Chọn phim <span className="text-red-400">*</span>
            </label>
            <select
              required
              value={movieId}
              onChange={(e) => setMovieId(e.target.value)}
              className="w-full h-11 px-3.5 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-secondary focus:outline-none focus:ring-1 focus:ring-secondary"
            >
              <option value="">-- Chọn phim --</option>
              {masterData.movies.map((m) => (
                <option key={m.id} value={m.id} className="bg-[#1c2028]">
                  {m.name} {m.duration ? `(${m.duration} phút)` : ""}
                </option>
              ))}
            </select>
          </div>

          {/* Screen Select (Grouped by Cinema) */}
          <div className="space-y-1.5">
            <label className="font-semibold text-slate-300">
              Chọn phòng chiếu <span className="text-red-400">*</span>
            </label>
            <select
              required
              value={screenId}
              onChange={(e) => setScreenId(e.target.value)}
              className="w-full h-11 px-3.5 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-secondary focus:outline-none focus:ring-1 focus:ring-secondary"
            >
              <option value="">-- Chọn phòng chiếu --</option>
              {masterData.cinemas.map((cinema) => (
                <optgroup
                  key={cinema.id}
                  label={cinema.name}
                  className="bg-[#1c2028] text-slate-300 font-bold"
                >
                  {cinema.screens?.map((scr) => (
                    <option
                      key={scr.id}
                      value={scr.id}
                      className="bg-[#161a21] text-slate-200"
                    >
                      {scr.code}
                    </option>
                  ))}
                </optgroup>
              ))}
            </select>
          </div>

          {/* Start Time */}
          <div className="space-y-1.5">
            <label className="font-semibold text-slate-300">
              Thời gian bắt đầu <span className="text-red-400">*</span>
            </label>
            <input
              type="datetime-local"
              required
              value={startAt}
              onChange={(e) => setStartAt(e.target.value)}
              className="w-full h-11 px-3.5 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-secondary focus:outline-none focus:ring-1 focus:ring-secondary font-mono"
            />
          </div>

          {/* Action buttons */}
          <div className="flex items-center justify-end gap-3 pt-4 border-t border-white/5">
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="h-10 px-5 rounded-xl border border-white/10 text-slate-300 hover:bg-white/5 font-semibold"
            >
              Hủy bỏ
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="h-10 px-6 rounded-xl bg-gradient-to-r from-primary to-secondary text-[#002f3b] font-bold shadow-lg shadow-secondary/20 hover:brightness-110 active:scale-95 transition-all flex items-center gap-2"
            >
              {isSubmitting && (
                <span className="material-symbols-outlined animate-spin text-sm">
                  progress_activity
                </span>
              )}
              <span>Xác nhận lịch chiếu</span>
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
