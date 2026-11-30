import React, { useState } from "react";
import { AdminLayout } from "../components/AdminLayout";
import { ConfigurePricingModal } from "../components/ConfigurePricingModal";
import type {
  ConfigurePricingPolicyDto,
  ScreenType,
  SeatType,
} from "../types/Pricing";
import { normalizeScreenType, normalizeSeatType } from "../types/Pricing";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import { usePricing, useConfigurePricingMutation } from "../hooks/usePricing";
import { useCinemasList } from "../hooks/useScreens";

const SCREEN_TYPES: ScreenType[] = ["TwoD", "ThreeD", "IMAX"];

const SEAT_TYPES: SeatType[] = ["Regular", "VIP", "Sweetbox"];

export const PricingManagement: React.FC = () => {
  const { success, error: toastError } = useToast();

  // Filters
  const [selectedCinemaId, setSelectedCinemaId] = useState<string>("");
  const [selectedScreenType, setSelectedScreenType] = useState<string>("");
  const [selectedSeatType, setSelectedSeatType] = useState<string>("");

  // Pagination
  const [pageNumber, setPageNumber] = useState<number>(1);
  const [pageSize] = useState<number>(10);

  // Modal
  const [isConfigModalOpen, setIsConfigModalOpen] = useState<boolean>(false);

  // TanStack Query
  const { data: cinemasData } = useCinemasList();
  const cinemas = cinemasData ?? [];

  const { data: pricingData, isLoading } = usePricing({
    pageNumber,
    pageSize,
    cinemaId: selectedCinemaId,
    screenType: selectedScreenType,
    seatType: selectedSeatType,
  });

  const configureMutation = useConfigurePricingMutation();

  const policies = pricingData?.items ?? [];
  const totalItems = pricingData?.totalItems ?? 0;
  const totalPages = pricingData?.totalPages ?? 1;

  // Handle Configure Submit
  const handleConfigureSubmit = async (dto: ConfigurePricingPolicyDto) => {
    try {
      const res = await configureMutation.mutateAsync(dto);
      success(res.message || "Thiết lập chính sách giá thành công!");
      setIsConfigModalOpen(false);
    } catch (error) {
      toastError(getApiErrorMessage(error, "Thiết lập chính sách giá thất bại."));
    }
  };

  const handleResetFilters = () => {
    setSelectedCinemaId("");
    setSelectedScreenType("");
    setSelectedSeatType("");
    setPageNumber(1);
  };

  // Seat Badge Formatter
  const renderSeatTypeBadge = (type: SeatType | string) => {
    const { label, className } = normalizeSeatType(type);
    return (
      <span
        className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-[11px] font-bold ${className}`}
      >
        {label}
      </span>
    );
  };

  // Screen Badge Formatter
  const renderScreenTypeBadge = (type: ScreenType | string) => {
    const { label, className } = normalizeScreenType(type);
    return (
      <span
        className={`px-2 py-0.5 rounded-md border font-black tracking-wider text-[11px] uppercase ${className}`}
      >
        {label}
      </span>
    );
  };

  const getCinemaName = (cinemaId: string) => {
    if (!cinemaId || cinemaId === "all") return "Tất cả rạp (Mặc định)";
    const found = cinemas.find((c) => c.id === cinemaId);
    return found ? found.name : "Rạp áp dụng";
  };

  return (
    <AdminLayout
      title="Quản lý Bảng Giá Vé"
      subtitle="Thiết lập đơn giá gốc, hệ số phòng chiếu, loại ghế và phụ thu cuối tuần theo từng cụm rạp"
    >
      <div className="space-y-6">
        {/* Filter and Action Bar */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-2xl">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            {/* Filter Dropdowns */}
            <div className="flex flex-1 flex-wrap items-center gap-3">
              {/* Cinema Dropdown */}
              <select
                value={selectedCinemaId}
                onChange={(e) => {
                  setSelectedCinemaId(e.target.value);
                  setPageNumber(1);
                }}
                className="rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="" className="bg-[#1c2028]">
                  Tất cả rạp
                </option>
                {cinemas.map((c) => (
                  <option key={c.id} value={c.id} className="bg-[#1c2028]">
                    {c.name}
                  </option>
                ))}
              </select>

              {/* Screen Type Dropdown */}
              <select
                value={selectedScreenType}
                onChange={(e) => {
                  setSelectedScreenType(e.target.value);
                  setPageNumber(1);
                }}
                className="rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="" className="bg-[#1c2028]">
                  Loại phòng chiếu
                </option>
                {SCREEN_TYPES.map((type) => (
                  <option key={type} value={type} className="bg-[#1c2028]">
                    {normalizeScreenType(type).label}
                  </option>
                ))}
              </select>

              {/* Seat Type Dropdown */}
              <select
                value={selectedSeatType}
                onChange={(e) => {
                  setSelectedSeatType(e.target.value);
                  setPageNumber(1);
                }}
                className="rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="" className="bg-[#1c2028]">
                  Loại ghế
                </option>
                {SEAT_TYPES.map((type) => (
                  <option key={type} value={type} className="bg-[#1c2028]">
                    {normalizeSeatType(type).label}
                  </option>
                ))}
              </select>

              {/* Reset Filter Button */}
              {(selectedCinemaId || selectedScreenType || selectedSeatType) && (
                <button
                  type="button"
                  onClick={handleResetFilters}
                  className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-400 hover:bg-white/10 hover:text-white transition-all"
                  title="Đặt lại bộ lọc"
                >
                  <span className="material-symbols-outlined text-base">
                    restart_alt
                  </span>
                </button>
              )}
            </div>

            {/* Configure Button */}
            <button
              type="button"
              onClick={() => setIsConfigModalOpen(true)}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-primary-container px-5 py-2.5 text-xs font-bold text-on-primary shadow-lg shadow-primary/25 hover:brightness-110 active:scale-95 transition-all whitespace-nowrap"
            >
              <span className="material-symbols-outlined text-lg">
                settings
              </span>
              <span>Thiết Lập Giá Hàng Loạt</span>
            </button>
          </div>
        </div>

        {/* Pricing Policies Table */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse min-w-[850px]">
              <thead className="border-b border-white/5 bg-white/[0.02]">
                <tr>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Loại vé
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Rạp áp dụng
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-right">
                    Giá gốc
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-center">
                    Hệ số (Phòng / Ghế)
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-right">
                    Giá ngày thường
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-right">
                    Giá cuối tuần
                  </th>
                </tr>
              </thead>

              <tbody className="divide-y divide-white/5 text-xs">
                {isLoading ? (
                  <tr>
                    <td
                      colSpan={6}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined animate-spin text-2xl text-primary">
                          progress_activity
                        </span>
                        <span>Đang tải bảng giá vé...</span>
                      </div>
                    </td>
                  </tr>
                ) : policies.length === 0 ? (
                  <tr>
                    <td
                      colSpan={6}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined text-4xl text-slate-600">
                          payments
                        </span>
                        <p className="font-semibold text-slate-300">
                          Không tìm thấy chính sách giá phù hợp
                        </p>
                        <p className="text-[11px] text-slate-500">
                          Hãy thử điều chỉnh bộ lọc hoặc thiết lập bảng giá mới.
                        </p>
                      </div>
                    </td>
                  </tr>
                ) : (
                  policies.map((p) => {
                    const cinemaName =
                      p.cinemaName || getCinemaName(p.cinemaId);
                    return (
                      <tr
                        key={p.id}
                        className="group transition-colors hover:bg-white/[0.02]"
                      >
                        {/* Ticket Type */}
                        <td className="px-6 py-4">
                          <div className="flex items-center gap-2.5">
                            {renderScreenTypeBadge(p.screenType)}
                            <span className="text-slate-600">•</span>
                            {renderSeatTypeBadge(p.seatType)}
                          </div>
                        </td>

                        {/* Cinema */}
                        <td className="px-6 py-4">
                          <span
                            className={
                              p.cinemaId && p.cinemaId !== "all"
                                ? "text-slate-200 font-medium"
                                : "text-slate-400 italic"
                            }
                          >
                            {cinemaName}
                          </span>
                        </td>

                        {/* Base Price */}
                        <td className="px-6 py-4 text-right font-mono text-xs text-slate-400">
                          {p.basePrice.toLocaleString()}{" "}
                          <span className="text-[10px] opacity-60">₫</span>
                        </td>

                        {/* Coefficients */}
                        <td className="px-6 py-4 text-center">
                          <div className="inline-flex items-center gap-1.5 text-[10px] font-semibold text-slate-300 bg-surface-container px-2.5 py-1 rounded-lg border border-white/5">
                            <span title="Hệ số Loại Phòng Chiếu">
                              P: x{p.screenCoefficient.toFixed(2)}
                            </span>
                            <span className="text-slate-600">|</span>
                            <span title="Hệ số Loại Ghế">
                              G: x{p.seatCoefficient.toFixed(2)}
                            </span>
                          </div>
                        </td>

                        {/* Weekday Price */}
                        <td className="px-6 py-4 text-right font-mono font-bold text-slate-100 text-xs">
                          {p.weekDayPrice.toLocaleString()}{" "}
                          <span className="text-[10px] opacity-60">₫</span>
                        </td>

                        {/* Weekend Price */}
                        <td className="px-6 py-4 text-right font-mono">
                          <div className="flex items-center justify-end gap-1.5">
                            <span className="text-xs font-bold text-secondary">
                              {p.weekendPrice.toLocaleString()}
                              <span className="text-[10px] opacity-60"> ₫</span>
                            </span>
                            <span className="text-[10px] text-slate-400 font-sans">
                              (x{p.weekendCoefficient.toFixed(1)})
                            </span>
                          </div>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>

          {/* Pagination bar */}
          <div className="flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-white/5 px-6 py-4 text-xs text-on-surface-variant">
            <div>
              Hiển thị <strong className="text-white">{policies.length}</strong>{" "}
              trên tổng số <strong className="text-white">{totalItems}</strong>{" "}
              mục
            </div>

            <div className="flex items-center gap-2">
              <button
                type="button"
                disabled={pageNumber <= 1}
                onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/10 bg-surface-container text-slate-300 transition-colors hover:bg-white/5 disabled:opacity-40 disabled:hover:bg-transparent"
              >
                <span className="material-symbols-outlined text-base">
                  chevron_left
                </span>
              </button>

              <span className="px-2 text-xs font-semibold text-slate-300">
                Trang {pageNumber} / {Math.max(1, totalPages)}
              </span>

              <button
                type="button"
                disabled={pageNumber >= totalPages}
                onClick={() => setPageNumber((p) => p + 1)}
                className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/10 bg-surface-container text-slate-300 transition-colors hover:bg-white/5 disabled:opacity-40 disabled:hover:bg-transparent"
              >
                <span className="material-symbols-outlined text-base">
                  chevron_right
                </span>
              </button>
            </div>
          </div>
        </div>
      </div>

      {/* Configure Pricing Modal */}
      <ConfigurePricingModal
        isOpen={isConfigModalOpen}
        onClose={() => setIsConfigModalOpen(false)}
        cinemas={cinemas}
        onSubmit={handleConfigureSubmit}
      />
    </AdminLayout>
  );
};

export default PricingManagement;
