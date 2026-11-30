import React, { useState } from "react";
import { AdminLayout } from "../components/AdminLayout";
import { ConcessionModal } from "../components/ConcessionModal";
import { DeleteConcessionDialog } from "../components/DeleteConcessionDialog";
import type {
  ConcessionDto,
  CreateConcessionDto,
  UpdateConcessionDto,
} from "../types/Concession";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import {
  useConcessions,
  useCreateConcessionMutation,
  useUpdateConcessionMutation,
  useDeleteConcessionMutation,
  useToggleConcessionStatusMutation,
} from "../hooks/useConcessions";

export const ConcessionManagement: React.FC = () => {
  const { success, error: toastError } = useToast();

  // State
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<"all" | "active" | "inactive">(
    "all",
  );

  // TanStack Query
  const { data, isLoading } = useConcessions({
    pageNumber,
    pageSize,
    search,
    statusFilter,
  });

  const createMutation = useCreateConcessionMutation();
  const updateMutation = useUpdateConcessionMutation();
  const deleteMutation = useDeleteConcessionMutation();
  const toggleStatusMutation = useToggleConcessionStatusMutation();

  const concessions = data?.items ?? [];
  const totalItems = data?.totalItems ?? 0;
  const totalPages = data?.totalPages ?? 1;

  // Modals state
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingConcession, setEditingConcession] =
    useState<ConcessionDto | null>(null);
  const [deletingConcession, setDeletingConcession] = useState<{
    id: string;
    name: string;
  } | null>(null);

  // Handlers
  const handleOpenAdd = () => {
    setEditingConcession(null);
    setIsModalOpen(true);
  };

  const handleOpenEdit = (concession: ConcessionDto) => {
    setEditingConcession(concession);
    setIsModalOpen(true);
  };

  const handleFormSubmit = async (
    formData: CreateConcessionDto | UpdateConcessionDto,
  ) => {
    try {
      if (editingConcession) {
        await updateMutation.mutateAsync({
          id: editingConcession.id,
          data: formData as UpdateConcessionDto,
        });
        success("Cập nhật thông tin dịch vụ thành công!");
      } else {
        await createMutation.mutateAsync(formData as CreateConcessionDto);
        success("Thêm dịch vụ mới thành công!");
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

  const handleToggleStatus = async (item: ConcessionDto) => {
    try {
      await toggleStatusMutation.mutateAsync(item);
      if (item.isActive) {
        success(`Đã ngưng hoạt động "${item.name}"`);
      } else {
        success(`Đã kích hoạt "${item.name}"`);
      }
    } catch (error) {
      toastError(
        getApiErrorMessage(error, "Không thể thay đổi trạng thái dịch vụ."),
      );
    }
  };

  const handleConfirmDelete = async () => {
    if (!deletingConcession) return;
    try {
      await deleteMutation.mutateAsync(deletingConcession.id);
      success(`Đã xóa dịch vụ "${deletingConcession.name}".`);
      setDeletingConcession(null);
    } catch (error) {
      toastError(getApiErrorMessage(error, "Xóa dịch vụ thất bại."));
    }
  };

  return (
    <AdminLayout
      title="Quản lý Bắp Nước & Dịch Vụ"
      subtitle="Quản lý danh sách combo bắp rang bơ, nước giải khát và dịch vụ ăn uống tại rạp"
    >
      <div className="space-y-6">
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
                  placeholder="Tìm dịch vụ theo tên..."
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
              <span>Thêm Dịch Vụ Mới</span>
            </button>
          </div>
        </div>

        {/* Concessions Table */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse min-w-[850px]">
              <thead className="border-b border-white/5 bg-white/[0.02]">
                <tr>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Tên dịch vụ
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Đơn giá
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Trạng thái
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Ngày tạo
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
                        <span>Đang tải danh sách dịch vụ & bắp nước...</span>
                      </div>
                    </td>
                  </tr>
                ) : concessions.length === 0 ? (
                  <tr>
                    <td
                      colSpan={5}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined text-4xl text-slate-600">
                          fastfood
                        </span>
                        <p className="font-semibold text-slate-300">
                          Không tìm thấy dữ liệu dịch vụ
                        </p>
                        <p className="text-[11px] text-slate-500">
                          Hãy thử tìm kiếm với từ khóa khác hoặc thêm dịch vụ mới.
                        </p>
                      </div>
                    </td>
                  </tr>
                ) : (
                  concessions.map((item) => (
                    <tr
                      key={item.id}
                      className="group transition-colors hover:bg-white/[0.02]"
                    >
                      {/* Name & Thumbnail */}
                      <td className="px-6 py-4">
                        <div className="flex items-center gap-4">
                          <div className="h-12 w-12 flex-shrink-0 overflow-hidden rounded-xl bg-surface-container border border-white/5">
                            {item.imageUrl ? (
                              <img
                                src={item.imageUrl}
                                alt={item.name}
                                className="h-full w-full object-cover group-hover:scale-105 transition-transform duration-300"
                                loading="lazy"
                              />
                            ) : (
                              <div className="flex h-full w-full items-center justify-center text-slate-500">
                                <span className="material-symbols-outlined text-xl">
                                  fastfood
                                </span>
                              </div>
                            )}
                          </div>
                          <div>
                            <p className="font-headline font-bold text-on-surface group-hover:text-primary transition-colors">
                              {item.name}
                            </p>
                            <p className="text-[10px] text-slate-500 font-mono">
                              ID: {item.id}
                            </p>
                          </div>
                        </div>
                      </td>

                      {/* Price */}
                      <td className="px-6 py-4">
                        <span className="font-mono font-bold text-secondary text-sm">
                          {item.price.toLocaleString()}{" "}
                          <span className="text-[10px] text-slate-400 font-sans">
                            VNĐ
                          </span>
                        </span>
                      </td>

                      {/* Status */}
                      <td className="px-6 py-4">
                        {item.isActive ? (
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

                      {/* CreatedAt */}
                      <td className="px-6 py-4 text-on-surface-variant font-mono">
                        {new Date(item.createdAt).toLocaleDateString("vi-VN", {
                          day: "2-digit",
                          month: "2-digit",
                          year: "numeric",
                          hour: "2-digit",
                          minute: "2-digit",
                        })}
                      </td>

                      {/* Actions */}
                      <td className="px-6 py-4 text-right">
                        <div className="inline-flex items-center gap-2">
                          {/* Sửa thông tin */}
                          <button
                            type="button"
                            onClick={() => handleOpenEdit(item)}
                            title="Chỉnh sửa thông tin"
                            className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-primary/50 hover:bg-primary/10 hover:text-primary"
                          >
                            <span className="material-symbols-outlined text-lg">
                              edit
                            </span>
                          </button>

                          {/* Toggle Kích hoạt / Ngưng hoạt động */}
                          <button
                            type="button"
                            onClick={() => handleToggleStatus(item)}
                            disabled={
                              toggleStatusMutation.isPending &&
                              toggleStatusMutation.variables?.id === item.id
                            }
                            title={
                              item.isActive
                                ? "Ngưng hoạt động dịch vụ này"
                                : "Kích hoạt dịch vụ này"
                            }
                            className={`flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 transition-all ${
                              item.isActive
                                ? "text-emerald-400 hover:border-red-500/50 hover:bg-red-500/10 hover:text-red-400"
                                : "text-slate-400 hover:border-emerald-500/50 hover:bg-emerald-500/10 hover:text-emerald-400"
                            }`}
                          >
                            {toggleStatusMutation.isPending &&
                            toggleStatusMutation.variables?.id === item.id ? (
                              <span className="material-symbols-outlined animate-spin text-base">
                                progress_activity
                              </span>
                            ) : (
                              <span className="material-symbols-outlined text-xl">
                                {item.isActive ? "toggle_on" : "toggle_off"}
                              </span>
                            )}
                          </button>

                          {/* Xóa dịch vụ */}
                          <button
                            type="button"
                            onClick={() =>
                              setDeletingConcession({
                                id: item.id,
                                name: item.name,
                              })
                            }
                            title="Xóa dịch vụ"
                            className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-red-500/50 hover:bg-red-500/10 hover:text-red-400"
                          >
                            <span className="material-symbols-outlined text-lg">
                              delete
                            </span>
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
              Hiển thị <strong className="text-white">{concessions.length}</strong> trên
              tổng số <strong className="text-white">{totalItems}</strong> mục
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

      {/* Modal Thêm / Sửa Dịch Vụ */}
      <ConcessionModal
        isOpen={isModalOpen}
        initialData={editingConcession}
        onClose={() => {
          setIsModalOpen(false);
          setEditingConcession(null);
        }}
        onSubmit={handleFormSubmit}
        onDelete={(id, name) => {
          setIsModalOpen(false);
          setEditingConcession(null);
          setDeletingConcession({ id, name });
        }}
      />

      {/* Modal Xóa Dịch Vụ */}
      <DeleteConcessionDialog
        isOpen={!!deletingConcession}
        concessionName={deletingConcession?.name || ""}
        onClose={() => setDeletingConcession(null)}
        onConfirm={handleConfirmDelete}
      />
    </AdminLayout>
  );
};

export default ConcessionManagement;
