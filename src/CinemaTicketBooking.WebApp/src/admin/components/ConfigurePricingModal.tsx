import React, { useState } from "react";
import type { CinemaDto } from "../types/Cinema";
import type {
  ConfigurePricingPolicyDto,
  ScreenType,
  SeatType,
} from "../types/Pricing";
import { normalizeScreenType, normalizeSeatType } from "../types/Pricing";
import { useToast } from "../../shared/contexts/ToastContext";

interface ConfigurePricingModalProps {
  isOpen: boolean;
  onClose: () => void;
  cinemas: CinemaDto[];
  onSubmit: (dto: ConfigurePricingPolicyDto) => Promise<void>;
}

const DEFAULT_SCREEN_COEFFS: Record<ScreenType, number> = {
  TwoD: 1.0,
  ThreeD: 1.2,
  IMAX: 1.5,
};

const DEFAULT_SEAT_COEFFS: Record<SeatType, number> = {
  Regular: 1.0,
  VIP: 1.2,
  Sweetbox: 1.5,
};

export const ConfigurePricingModal: React.FC<ConfigurePricingModalProps> = ({
  isOpen,
  onClose,
  cinemas,
  onSubmit,
}) => {
  const { error: toastError } = useToast();

  const [cinemaId, setCinemaId] = useState<string>("");
  const [basePrice, setBasePrice] = useState<number>(75000);
  const [weekendCoefficient, setWeekendCoefficient] = useState<number>(1.2);

  const [screenCoeffs, setScreenCoeffs] = useState<Record<string, number>>({
    ...DEFAULT_SCREEN_COEFFS,
  });

  const [seatCoeffs, setSeatCoeffs] = useState<Record<string, number>>({
    ...DEFAULT_SEAT_COEFFS,
  });

  const [isSubmitting, setIsSubmitting] = useState(false);

  if (!isOpen) return null;

  const handleScreenChange = (type: string, val: number) => {
    setScreenCoeffs((prev) => ({
      ...prev,
      [type]: val,
    }));
  };

  const handleSeatChange = (type: string, val: number) => {
    setSeatCoeffs((prev) => ({
      ...prev,
      [type]: val,
    }));
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!cinemaId) {
      toastError("Vui lòng chọn rạp áp dụng");
      return;
    }
    if (basePrice <= 0) {
      toastError("Giá gốc phải lớn hơn 0");
      return;
    }

    try {
      setIsSubmitting(true);
      await onSubmit({
        cinemaId,
        basePrice,
        weekendCoefficient,
        screenCoefficients: screenCoeffs,
        seatCoefficients: seatCoeffs,
      });
      onClose();
    } catch {
      // Handled in caller
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm overflow-y-auto">
      <div className="relative w-full max-w-2xl rounded-3xl border border-white/10 bg-[#161a21] shadow-2xl my-8 overflow-hidden max-h-[90vh] flex flex-col">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-white/5 px-6 py-4">
          <div className="flex items-center gap-3">
            <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary/20 text-primary">
              <span className="material-symbols-outlined text-xl">
                payments
              </span>
            </span>
            <div>
              <h3 className="font-headline text-lg font-bold text-on-surface">
                THIẾT LẬP BẢNG GIÁ HÀNG LOẠT
              </h3>
              <p className="text-xs text-on-surface-variant">
                Hệ số loại phòng và loại ghế sẽ được nhân tự động từ giá gốc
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

        {/* Form Body */}
        <form
          onSubmit={handleSubmit}
          className="p-6 space-y-5 overflow-y-auto flex-1"
        >
          {/* Main Info */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div className="sm:col-span-2 space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Rạp áp dụng <span className="text-red-400">*</span>
              </label>
              <select
                value={cinemaId}
                onChange={(e) => setCinemaId(e.target.value)}
                required
                className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="" disabled className="bg-[#1c2028]">
                  -- Chọn rạp áp dụng --
                </option>
                {cinemas.map((c) => (
                  <option key={c.id} value={c.id} className="bg-[#1c2028]">
                    {c.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Giá gốc cơ bản (Base Price){" "}
                <span className="text-red-400">*</span>
              </label>
              <div className="relative">
                <input
                  type="number"
                  min="10000"
                  step="1000"
                  value={basePrice}
                  onChange={(e) => setBasePrice(Number(e.target.value))}
                  required
                  className="w-full rounded-xl border border-white/10 bg-surface-container py-2.5 pl-3.5 pr-10 text-xs font-mono font-bold text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
                <span className="absolute right-3.5 top-2.5 text-xs text-slate-500 font-mono">
                  ₫
                </span>
              </div>
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Hệ số Cuối tuần (Multiplier){" "}
                <span className="text-red-400">*</span>
              </label>
              <div className="relative">
                <input
                  type="number"
                  min="1.0"
                  max="3.0"
                  step="0.05"
                  value={weekendCoefficient}
                  onChange={(e) =>
                    setWeekendCoefficient(Number(e.target.value))
                  }
                  required
                  className="w-full rounded-xl border border-white/10 bg-surface-container py-2.5 pl-3.5 pr-10 text-xs font-mono font-bold text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
                <span className="absolute right-3.5 top-2.5 text-xs text-slate-500 font-mono">
                  x
                </span>
              </div>
            </div>
          </div>

          {/* Screen Coefficients */}
          <div className="rounded-2xl border border-white/5 bg-white/[0.02] p-4 space-y-3">
            <div className="flex items-center justify-between">
              <span className="text-[11px] font-bold uppercase tracking-wider text-slate-300 flex items-center gap-1.5">
                <span className="material-symbols-outlined text-base text-primary">
                  tv_gen
                </span>
                Hệ số theo Loại phòng chiếu
              </span>
            </div>
            <div className="grid grid-cols-3 gap-2.5">
              {Object.keys(DEFAULT_SCREEN_COEFFS).map((type) => (
                <div
                  key={type}
                  className="bg-surface-container p-2.5 rounded-xl border border-white/5"
                >
                  <label className="block text-[11px] font-bold text-slate-400 mb-1 truncate">
                    {normalizeScreenType(type).label}
                  </label>
                  <input
                    type="number"
                    step="0.05"
                    min="0.5"
                    max="5.0"
                    value={screenCoeffs[type] ?? 1.0}
                    onChange={(e) =>
                      handleScreenChange(type, Number(e.target.value))
                    }
                    required
                    className="w-full py-1 px-2.5 rounded-lg bg-black/40 border border-white/10 text-slate-200 font-mono text-xs focus:border-primary focus:outline-none"
                  />
                </div>
              ))}
            </div>
          </div>

          {/* Seat Coefficients */}
          <div className="rounded-2xl border border-white/5 bg-white/[0.02] p-4 space-y-3">
            <div className="flex items-center justify-between">
              <span className="text-[11px] font-bold uppercase tracking-wider text-slate-300 flex items-center gap-1.5">
                <span className="material-symbols-outlined text-base text-amber-400">
                  event_seat
                </span>
                Hệ số theo Loại ghế
              </span>
            </div>
            <div className="grid grid-cols-3 gap-3">
              {Object.keys(DEFAULT_SEAT_COEFFS).map((type) => (
                <div
                  key={type}
                  className="bg-surface-container p-3 rounded-xl border border-white/5"
                >
                  <label className="block text-[11px] font-bold text-slate-400 mb-1">
                    {normalizeSeatType(type).label}
                  </label>
                  <input
                    type="number"
                    step="0.05"
                    min="0.5"
                    max="5.0"
                    value={seatCoeffs[type] ?? 1.0}
                    onChange={(e) =>
                      handleSeatChange(type, Number(e.target.value))
                    }
                    required
                    className="w-full py-1.5 px-3 rounded-lg bg-black/40 border border-white/10 text-slate-200 font-mono text-xs focus:border-primary focus:outline-none"
                  />
                </div>
              ))}
            </div>
          </div>

          {/* Action buttons */}
          <div className="flex items-center justify-end gap-3 border-t border-white/5 pt-4">
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="rounded-xl border border-white/10 bg-white/5 px-4 py-2.5 text-xs font-bold text-slate-300 hover:bg-white/10 transition-colors disabled:opacity-40"
            >
              Hủy bỏ
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-primary-container px-6 py-2.5 text-xs font-bold text-on-primary shadow-lg shadow-primary/25 hover:brightness-110 active:scale-95 transition-all disabled:opacity-50"
            >
              {isSubmitting ? (
                <>
                  <span className="material-symbols-outlined animate-spin text-base">
                    progress_activity
                  </span>
                  <span>Đang cập nhật...</span>
                </>
              ) : (
                <>
                  <span className="material-symbols-outlined text-base">
                    save
                  </span>
                  <span>Lưu bảng giá hàng loạt</span>
                </>
              )}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
