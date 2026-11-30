import React, { useState } from "react";
import { Link } from "react-router-dom";
import { AdminLayout } from "../components/AdminLayout";
import { CinemaModal } from "../components/CinemaModal";
import type {
  CinemaDto,
  CreateCinemaDto,
  UpdateCinemaDto,
} from "../types/Cinema";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import {
  useCinemas,
  useCreateCinemaMutation,
  useUpdateCinemaMutation,
  useToggleCinemaStatusMutation,
} from "../hooks/useCinemas";

export const CinemaManagement: React.FC = () => {
  const { success, error: toastError } = useToast();

  // State
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<
    "all" | "active" | "inactive"
  >("all");

  // TanStack Query
  const { data, isLoading } = useCinemas({
    pageNumber,
    pageSize,
    search,
    statusFilter,
  });

  const createMutation = useCreateCinemaMutation();
  const updateMutation = useUpdateCinemaMutation();
  const toggleStatusMutation = useToggleCinemaStatusMutation();

  const cinemas = data?.items ?? [];
  const totalItems = data?.totalItems ?? 0;
  const totalPages = data?.totalPages ?? 1;

  // Modal state
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingCinema, setEditingCinema] = useState<CinemaDto | null>(null);

  // Handlers
  const handleOpenAdd = () => {
    setEditingCinema(null);
    setIsModalOpen(true);
  };

  const handleOpenEdit = (cinema: CinemaDto) => {
    setEditingCinema(cinema);
    setIsModalOpen(true);
  };

  const handleFormSubmit = async (
    formData: CreateCinemaDto | UpdateCinemaDto,
  ) => {
    try {
      if (editingCinema) {
        await updateMutation.mutateAsync({
          id: editingCinema.id,
          data: formData as UpdateCinemaDto,
        });
        success("Cập nhật thông tin rạp thành công!");
      } else {
        await createMutation.mutateAsync(formData as CreateCinemaDto);
        success("Thêm rạp chiếu mới thành công!");
      }
      setIsModalOpen(false);
    } catch (error) {
      toastError(
        getApiErrorMessage(
          error,
          "Thao tác thất bại, vui lòng kiểm tra lại kết nối.",
        ),
      );
    }
  };

  const handleToggleStatus = async (cinema: CinemaDto) => {
    try {
      await toggleStatusMutation.mutateAsync({
        id: cinema.id,
        isActive: cinema.isActive,
      });
      if (cinema.isActive) {
        success(`Đã ngưng hoạt động rạp "${cinema.name}"`);
      } else {
        success(`Đã kích hoạt rạp "${cinema.name}"`);
      }
    } catch (error) {
      toastError(
        getApiErrorMessage(error, "Không thể thay đổi trạng thái rạp chiếu."),
      );
    }
  };

  // Tính thống kê nhanh
  const activeCount = cinemas.filter((c) => c.isActive).length;
  const inactiveCount = cinemas.length - activeCount;

  return (
    <AdminLayout
      title="Quản lý Rạp Chiếu"
      subtitle="Quản lý danh sách cụm rạp, địa chỉ và trạng thái hoạt động trên toàn hệ thống"
    >
      <div className="space-y-6">
        {/* Statistics Cards */}
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between">
            <div className="space-y-1">
              <p className="text-[11px] font-bold tracking-wider uppercase text-on-surface-variant">
                Tổng Cụm Rạp
              </p>
              <p className="text-2xl font-black text-on-surface font-headline">
                {totalItems}
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-primary/10 text-primary">
              <span className="material-symbols-outlined text-2xl">
                theater_comedy
              </span>
            </div>
          </div>

          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between">
            <div className="space-y-1">
              <p className="text-[11px] font-bold tracking-wider uppercase text-emerald-400">
                Đang Hoạt Động
              </p>
              <p className="text-2xl font-black text-emerald-400 font-headline">
                {activeCount}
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
              <p className="text-[11px] font-bold tracking-wider uppercase text-red-400">
                Tạm Ngưng
              </p>
              <p className="text-2xl font-black text-red-400 font-headline">
                {inactiveCount}
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-red-500/10 text-red-400">
              <span className="material-symbols-outlined text-2xl">
                pause_circle
              </span>
            </div>
          </div>
        </div>

        {/* Filter and Action Bar */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-2xl">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            {/* Search & Filter */}
            <div className="flex flex-1 flex-col gap-3 sm:flex-row sm:items-center max-w-xl">
              <div className="relative flex-1">
                <span className="material-symbols-outlined absolute left-3.5 top-1/2 -translate-y-1/2 text-lg text-slate-500">
                  search
                </span>
                <input
                  type="text"
                  value={search}
                  onChange={(e) => {
                    setSearch(e.target.value);
                    setPageNumber(1);
                  }}
                  placeholder="Tìm rạp theo tên, địa chỉ..."
                  className="w-full rounded-xl border border-white/10 bg-surface-container py-2.5 pl-10 pr-4 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              {/* Status Filter */}
              <select
                value={statusFilter}
                onChange={(e) => {
                  setStatusFilter(
                    e.target.value as "all" | "active" | "inactive",
                  );
                  setPageNumber(1);
                }}
                className="rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="all" className="bg-[#1c2028]">
                  Tất cả trạng thái
                </option>
                <option value="active" className="bg-[#1c2028]">
                  Đang hoạt động
                </option>
                <option value="inactive" className="bg-[#1c2028]">
                  Tạm ngưng
                </option>
              </select>
            </div>

            {/* Add Button */}
            <button
              type="button"
              onClick={handleOpenAdd}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-primary-container px-5 py-2.5 text-xs font-bold text-on-primary shadow-lg shadow-primary/25 hover:brightness-110 active:scale-95 transition-all whitespace-nowrap"
            >
              <span className="material-symbols-outlined text-lg">add</span>
              <span>Thêm Rạp Mới</span>
            </button>
          </div>
        </div>

        {/* Cinemas Table */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse min-w-[850px]">
              <thead className="border-b border-white/5 bg-white/[0.02]">
                <tr>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Rạp chiếu
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Địa chỉ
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
                      colSpan={4}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined animate-spin text-2xl text-primary">
                          progress_activity
                        </span>
                        <span>Đang tải danh sách rạp chiếu...</span>
                      </div>
                    </td>
                  </tr>
                ) : cinemas.length === 0 ? (
                  <tr>
                    <td
                      colSpan={4}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined text-4xl text-slate-600">
                          store
                        </span>
                        <p className="font-semibold text-slate-300">
                          Không tìm thấy dữ liệu rạp
                        </p>
                        <p className="text-[11px] text-slate-500">
                          Hãy thử tìm kiếm với từ khóa khác hoặc tạo rạp mới.
                        </p>
                      </div>
                    </td>
                  </tr>
                ) : (
                  cinemas.map((cinema) => (
                    <tr
                      key={cinema.id}
                      className="group transition-colors hover:bg-white/[0.02]"
                    >
                      {/* Name & Thumbnail */}
                      <td className="px-6 py-4">
                        <div className="flex items-center gap-4">
                          <div className="h-12 w-12 flex-shrink-0 overflow-hidden rounded-xl bg-surface-container border border-white/5">
                            {cinema.imageUrl ? (
                              <img
                                src={cinema.imageUrl}
                                alt={cinema.name}
                                className="h-full w-full object-cover group-hover:scale-105 transition-transform duration-300"
                                loading="lazy"
                              />
                            ) : (
                              <div className="flex h-full w-full items-center justify-center text-slate-500">
                                <span className="material-symbols-outlined text-xl">
                                  store
                                </span>
                              </div>
                            )}
                          </div>
                          <div>
                            <p className="font-headline font-bold text-on-surface group-hover:text-primary transition-colors">
                              {cinema.name}
                            </p>
                            <p className="text-[10px] text-slate-500 font-mono">
                              ID: {cinema.id}
                            </p>
                          </div>
                        </div>
                      </td>

                      {/* Address */}
                      <td className="px-6 py-4 text-on-surface-variant max-w-sm">
                        <div className="flex items-start gap-1.5">
                          <span className="material-symbols-outlined text-sm text-slate-400 mt-0.5 flex-shrink-0">
                            location_on
                          </span>
                          <span className="line-clamp-2">{cinema.address}</span>
                        </div>
                      </td>

                      {/* Status */}
                      <td className="px-6 py-4">
                        {cinema.isActive ? (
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
                          {/* Quản lý phòng chiếu */}
                          <Link
                            to={`/admin/screens?cinemaId=${cinema.id}`}
                            title="Quản lý phòng chiếu"
                            className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-secondary/50 hover:bg-secondary/10 hover:text-secondary"
                          >
                            <span className="material-symbols-outlined text-lg">
                              dataset
                            </span>
                          </Link>

                          {/* Sửa thông tin */}
                          <button
                            type="button"
                            onClick={() => handleOpenEdit(cinema)}
                            title="Chỉnh sửa thông tin rạp"
                            className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-primary/50 hover:bg-primary/10 hover:text-primary"
                          >
                            <span className="material-symbols-outlined text-lg">
                              edit
                            </span>
                          </button>

                          {/* Toggle Kích hoạt / Ngưng hoạt động */}
                          <button
                            type="button"
                            onClick={() => handleToggleStatus(cinema)}
                            disabled={
                              toggleStatusMutation.isPending &&
                              toggleStatusMutation.variables?.id === cinema.id
                            }
                            title={
                              cinema.isActive
                                ? "Ngưng hoạt động rạp này"
                                : "Kích hoạt rạp này"
                            }
                            className={`flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 transition-all ${
                              cinema.isActive
                                ? "text-emerald-400 hover:border-red-500/50 hover:bg-red-500/10 hover:text-red-400"
                                : "text-slate-400 hover:border-emerald-500/50 hover:bg-emerald-500/10 hover:text-emerald-400"
                            }`}
                          >
                            {toggleStatusMutation.isPending &&
                            toggleStatusMutation.variables?.id === cinema.id ? (
                              <span className="material-symbols-outlined animate-spin text-base">
                                progress_activity
                              </span>
                            ) : (
                              <span className="material-symbols-outlined text-xl">
                                {cinema.isActive ? "toggle_on" : "toggle_off"}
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
              Hiển thị <strong className="text-white">{cinemas.length}</strong>{" "}
              trên tổng số <strong className="text-white">{totalItems}</strong>{" "}
              rạp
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

      {/* Modal Thêm / Sửa Rạp */}
      <CinemaModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onSubmit={handleFormSubmit}
        initialData={editingCinema}
      />
    </AdminLayout>
  );
};

export default CinemaManagement;
