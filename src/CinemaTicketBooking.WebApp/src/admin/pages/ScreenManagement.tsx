import React, { useState } from "react";
import { useSearchParams } from "react-router-dom";
import { AdminLayout } from "../components/AdminLayout";
import { ScreenDesignerModal } from "../components/ScreenDesignerModal";
import { ScreenSeatMaintenanceModal } from "../components/ScreenSeatMaintenanceModal";
import type {
  CreateScreenDto,
  ScreenDto,
  UpdateScreenDto,
} from "../types/Screen";
import { ScreenTypeName, type ScreenType } from "../types/Screen";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import {
  useScreens,
  useCinemasList,
  useCreateScreenMutation,
  useUpdateScreenMutation,
  useToggleScreenStatusMutation,
} from "../hooks/useScreens";

export const ScreenManagement: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [searchParams, setSearchParams] = useSearchParams();

  // Params from query
  const queryCinemaId = searchParams.get("cinemaId") || "";

  // Data states
  const [selectedCinemaId, setSelectedCinemaId] = useState(queryCinemaId);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [searchTerm, setSearchTerm] = useState("");

  // TanStack Query
  const { data: cinemasData } = useCinemasList();
  const cinemas = cinemasData ?? [];

  const { data, isLoading, refetch } = useScreens({
    pageNumber,
    pageSize,
    cinemaId: selectedCinemaId,
    search: searchTerm,
  });

  const createMutation = useCreateScreenMutation();
  const updateMutation = useUpdateScreenMutation();
  const toggleStatusMutation = useToggleScreenStatusMutation();

  const screens = data?.items ?? [];
  const totalItems = data?.totalItems ?? 0;
  const totalPages = data?.totalPages ?? 1;

  // Modals state
  const [isDesignerOpen, setIsDesignerOpen] = useState(false);
  const [editingScreen, setEditingScreen] = useState<ScreenDto | null>(null);

  const [isMaintenanceOpen, setIsMaintenanceOpen] = useState(false);
  const [maintenanceScreen, setMaintenanceScreen] = useState<{
    id: string;
    code: string;
  } | null>(null);

  // Sync selectedCinemaId to URL params
  const handleCinemaChange = (cid: string) => {
    setSelectedCinemaId(cid);
    setPageNumber(1);
    if (cid) {
      setSearchParams({ cinemaId: cid });
    } else {
      setSearchParams({});
    }
  };

  const handleResetFilter = () => {
    setSelectedCinemaId("");
    setSearchTerm("");
    setPageNumber(1);
    setSearchParams({});
  };

  // Handlers for modal
  const handleOpenAdd = () => {
    setEditingScreen(null);
    setIsDesignerOpen(true);
  };

  const handleOpenEdit = (screen: ScreenDto) => {
    setEditingScreen(screen);
    setIsDesignerOpen(true);
  };

  const handleOpenMaintenance = (screen: ScreenDto) => {
    setMaintenanceScreen({ id: screen.id, code: screen.code });
    setIsMaintenanceOpen(true);
  };

  const handleDesignerSubmit = async (
    formData: CreateScreenDto | UpdateScreenDto,
  ) => {
    try {
      if (editingScreen) {
        await updateMutation.mutateAsync({
          id: editingScreen.id,
          data: formData as UpdateScreenDto,
        });
        success("Cập nhật thiết kế phòng chiếu thành công!");
      } else {
        await createMutation.mutateAsync(formData as CreateScreenDto);
        success("Tạo phòng chiếu mới thành công!");
      }
      setIsDesignerOpen(false);
    } catch (error) {
      toastError(
        getApiErrorMessage(
          error,
          "Thao tác thất bại, vui lòng kiểm tra kết nối.",
        ),
      );
    }
  };

  const handleToggleScreenStatus = async (screen: ScreenDto) => {
    try {
      await toggleStatusMutation.mutateAsync({
        id: screen.id,
        isActive: screen.isActive,
      });
      if (screen.isActive) {
        success(`Đã ngưng hoạt động phòng "${screen.code}"`);
      } else {
        success(`Đã kích hoạt phòng "${screen.code}"`);
      }
    } catch (error) {
      toastError(getApiErrorMessage(error, "Không thể thay đổi trạng thái phòng."));
    }
  };

  // Quick stats
  const activeScreensCount = screens.filter((s) => s.isActive).length;
  const totalCapacity = screens.reduce(
    (sum, s) => sum + (s.totalSeats || 0),
    0,
  );

  const getScreenTypeBadge = (type: ScreenType | string | number) => {
    const raw = String(type).toUpperCase();
    if (raw === "IMAX" || raw === "2") {
      return (
        <span className="rounded-lg border border-secondary/40 bg-secondary/10 px-2.5 py-1 text-[11px] font-bold text-secondary shadow-[0_0_8px_rgba(0,244,254,0.15)]">
          {raw}
        </span>
      );
    }
    if (raw === "THREED" || raw === "3D" || raw === "1") {
      return (
        <span className="rounded-lg border border-purple-500/30 bg-purple-500/10 px-2.5 py-1 text-[11px] font-bold text-purple-300">
          {raw}
        </span>
      );
    }
    return (
      <span className="rounded-lg border border-white/10 bg-white/5 px-2.5 py-1 text-[11px] font-bold text-slate-300">
        {ScreenTypeName[String(type)] || "2D"}
      </span>
    );
  };

  return (
    <AdminLayout
      title="Quản lý Phòng Chiếu"
      subtitle="Thiết kế sơ đồ ma trận ghế, phân loại phòng (2D/3D/IMAX) và bảo trì ghế ngồi"
    >
      <div className="space-y-6">
        {/* Quick Stats Cards */}
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between">
            <div className="space-y-1">
              <p className="text-[11px] font-bold tracking-wider uppercase text-on-surface-variant">
                Tổng Phòng Chiếu
              </p>
              <p className="text-2xl font-black text-on-surface font-headline">
                {totalItems}
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-primary/10 text-primary">
              <span className="material-symbols-outlined text-2xl">
                sensors
              </span>
            </div>
          </div>

          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between">
            <div className="space-y-1">
              <p className="text-[11px] font-bold tracking-wider uppercase text-emerald-400">
                Đang Hoạt Động
              </p>
              <p className="text-2xl font-black text-emerald-400 font-headline">
                {activeScreensCount}
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-emerald-500/10 text-emerald-400">
              <span className="material-symbols-outlined text-2xl">
                check_circle
              </span>
            </div>
          </div>

          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between">
            <div className="space-y-1">
              <p className="text-[11px] font-bold tracking-wider uppercase text-secondary">
                Tổng Ghế Toàn Bộ Phòng
              </p>
              <p className="text-2xl font-black text-secondary font-headline">
                {totalCapacity}
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-secondary/10 text-secondary">
              <span className="material-symbols-outlined text-2xl">
                event_seat
              </span>
            </div>
          </div>
        </div>

        {/* Filter and Action Bar */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-2xl">
          <div className="flex flex-col xl:flex-row xl:items-center xl:justify-between gap-4">
            <div className="flex flex-1 flex-col sm:flex-row items-center gap-3">
              {/* Select Cinema */}
              <div className="w-full sm:w-60">
                <select
                  value={selectedCinemaId}
                  onChange={(e) => handleCinemaChange(e.target.value)}
                  className="w-full h-10 px-3.5 rounded-xl bg-surface-container border border-white/10 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary cursor-pointer"
                >
                  <option value="" className="bg-[#1c2028]">
                    -- Tất cả cụm rạp --
                  </option>
                  {cinemas.map((c) => (
                    <option key={c.id} value={c.id} className="bg-[#1c2028]">
                      {c.name}
                    </option>
                  ))}
                </select>
              </div>

              {/* Search Code */}
              <div className="relative w-full sm:w-64">
                <span className="material-symbols-outlined absolute left-3 top-1/2 -translate-y-1/2 text-lg text-slate-500">
                  search
                </span>
                <input
                  type="text"
                  value={searchTerm}
                  onChange={(e) => {
                    setSearchTerm(e.target.value);
                    setPageNumber(1);
                  }}
                  placeholder="Tìm theo mã phòng..."
                  className="w-full h-10 pl-9 pr-3 rounded-xl bg-surface-container border border-white/10 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              {/* Reset filter */}
              <button
                type="button"
                onClick={handleResetFilter}
                title="Làm mới bộ lọc"
                className="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-xl border border-white/10 bg-surface-container text-slate-400 hover:text-white transition-colors"
              >
                <span className="material-symbols-outlined text-lg">
                  restart_alt
                </span>
              </button>
            </div>

            {/* Add Screen Button */}
            <button
              type="button"
              onClick={handleOpenAdd}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-primary-container px-5 py-2.5 text-xs font-bold text-on-primary shadow-lg shadow-primary/25 hover:brightness-110 active:scale-95 transition-all whitespace-nowrap self-stretch sm:self-auto"
            >
              <span className="material-symbols-outlined text-lg">add</span>
              <span>Thêm Phòng Mới</span>
            </button>
          </div>
        </div>

        {/* Screens Table */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse min-w-[850px]">
              <thead className="border-b border-white/5 bg-white/[0.02]">
                <tr>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Phòng chiếu
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Loại phòng
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Số ghế khả dụng
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Trạng thái
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-right">
                    Thao tác
                  </th>
                </tr>
              </thead>

              <tbody className="divide-y divide-white/5 text-xs">
                {isLoading ? (
                  <tr>
                    <td
                      colSpan={5}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined animate-spin text-2xl text-primary">
                          progress_activity
                        </span>
                        <span>Đang tải danh sách phòng chiếu...</span>
                      </div>
                    </td>
                  </tr>
                ) : screens.length === 0 ? (
                  <tr>
                    <td
                      colSpan={5}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined text-4xl text-slate-600">
                          tv_off
                        </span>
                        <p className="font-semibold text-slate-300">
                          Không tìm thấy phòng chiếu nào
                        </p>
                        <p className="text-[11px] text-slate-500">
                          Thử chọn cụm rạp khác hoặc tạo thiết kế phòng mới.
                        </p>
                      </div>
                    </td>
                  </tr>
                ) : (
                  screens.map((screen) => (
                    <tr
                      key={screen.id}
                      className="group transition-colors hover:bg-white/[0.02]"
                    >
                      {/* Code & Cinema info */}
                      <td className="px-6 py-4">
                        <div className="flex items-center gap-4">
                          <div className="flex h-12 w-12 flex-shrink-0 items-center justify-center rounded-xl bg-surface-container border border-white/5 text-primary">
                            <span className="material-symbols-outlined text-2xl">
                              sensors
                            </span>
                          </div>
                          <div>
                            <p className="font-headline font-bold text-on-surface group-hover:text-primary transition-colors">
                              {screen.code}
                            </p>
                            <p className="text-[10px] text-slate-500 font-mono">
                              ID: {screen.id}
                            </p>
                          </div>
                        </div>
                      </td>

                      {/* Screen Type */}
                      <td className="px-6 py-4">
                        {getScreenTypeBadge(screen.screenType)}
                      </td>

                      {/* Seats count */}
                      <td className="px-6 py-4">
                        <span className="font-bold text-slate-200">
                          {screen.activeSeatCount} / {screen.totalSeats}
                        </span>
                        <span className="text-slate-500 ml-1">ghế</span>
                      </td>

                      {/* Status */}
                      <td className="px-6 py-4">
                        {screen.isActive ? (
                          <span className="inline-flex items-center gap-1.5 rounded-full border border-emerald-500/20 bg-emerald-500/10 px-2.5 py-1 text-[11px] font-bold text-emerald-400">
                            <span className="material-symbols-outlined text-sm">
                              check_circle
                            </span>
                            Đang hoạt động
                          </span>
                        ) : (
                          <span className="inline-flex items-center gap-1.5 rounded-full border border-red-500/20 bg-red-500/10 px-2.5 py-1 text-[11px] font-bold text-red-400">
                            <span className="material-symbols-outlined text-sm">
                              pause_circle
                            </span>
                            Tạm ngưng
                          </span>
                        )}
                      </td>

                      {/* Actions */}
                      <td className="px-6 py-4 text-right">
                        <div className="inline-flex items-center gap-2">
                          {/* Sơ đồ & Bảo trì ghế */}
                          <button
                            type="button"
                            onClick={() => handleOpenMaintenance(screen)}
                            title="Quản lý & Bảo trì từng ghế"
                            className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-secondary/50 hover:bg-secondary/10 hover:text-secondary"
                          >
                            <span className="material-symbols-outlined text-lg">
                              settings
                            </span>
                          </button>

                          {/* Sửa thiết kế phòng */}
                          <button
                            type="button"
                            onClick={() => handleOpenEdit(screen)}
                            title="Cập nhật thiết kế phòng chiếu"
                            className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-primary/50 hover:bg-primary/10 hover:text-primary"
                          >
                            <span className="material-symbols-outlined text-lg">
                              edit
                            </span>
                          </button>

                          {/* Bật / Tắt phòng */}
                          <button
                            type="button"
                            onClick={() => handleToggleScreenStatus(screen)}
                            disabled={
                              toggleStatusMutation.isPending &&
                              toggleStatusMutation.variables?.id === screen.id
                            }
                            title={
                              screen.isActive
                                ? "Ngưng hoạt động phòng này"
                                : "Kích hoạt mở phòng này"
                            }
                            className={`flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 transition-all ${
                              screen.isActive
                                ? "text-emerald-400 hover:border-red-500/50 hover:bg-red-500/10 hover:text-red-400"
                                : "text-slate-400 hover:border-emerald-500/50 hover:bg-emerald-500/10 hover:text-emerald-400"
                            }`}
                          >
                            {toggleStatusMutation.isPending &&
                            toggleStatusMutation.variables?.id === screen.id ? (
                              <span className="material-symbols-outlined animate-spin text-base">
                                progress_activity
                              </span>
                            ) : (
                              <span className="material-symbols-outlined text-xl">
                                {screen.isActive ? "toggle_on" : "toggle_off"}
                              </span>
                            )}
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>

          {/* Pagination bar */}
          <div className="flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-white/5 px-6 py-4 text-xs text-on-surface-variant">
            <div>
              Hiển thị <strong className="text-white">{screens.length}</strong>{" "}
              trên tổng số <strong className="text-white">{totalItems}</strong>{" "}
              phòng chiếu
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

      {/* Interactive Screen Designer Modal (Full screen) */}
      <ScreenDesignerModal
        isOpen={isDesignerOpen}
        onClose={() => setIsDesignerOpen(false)}
        onSubmit={handleDesignerSubmit}
        initialData={editingScreen}
        cinemas={cinemas}
        defaultCinemaId={selectedCinemaId}
      />

      {/* Seat Maintenance Modal */}
      <ScreenSeatMaintenanceModal
        isOpen={isMaintenanceOpen}
        onClose={() => setIsMaintenanceOpen(false)}
        screenId={maintenanceScreen?.id || null}
        screenCode={maintenanceScreen?.code}
        onSeatsUpdated={() => refetch()}
      />
    </AdminLayout>
  );
};

export default ScreenManagement;
