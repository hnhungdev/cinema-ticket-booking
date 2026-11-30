import React, { useState } from "react";
import { AdminLayout } from "../components/AdminLayout";
import { MovieModal } from "../components/MovieModal";
import { UpdateReleasePeriodModal } from "../components/UpdateReleasePeriodModal";
import { DeleteMovieDialog } from "../components/DeleteMovieDialog";
import type {
  CreateMovieDto,
  MovieDto,
  MovieStatus,
  UpdateMovieDto,
  UpdateReleasePeriodDto,
} from "../types/Movie";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import {
  useMovies,
  useCreateMovieMutation,
  useUpdateMovieMutation,
  useUpdateReleasePeriodMutation,
  useDeleteMovieMutation,
} from "../hooks/useMovies";

const STATUS_FILTERS: { label: string; value?: MovieStatus }[] = [
  { label: "Tất cả trạng thái" },
  { label: "Đang chiếu (NowShowing)", value: "NowShowing" },
  { label: "Sắp chiếu (Upcoming)", value: "Upcoming" },
  { label: "Ngừng chiếu (NoShow)", value: "NoShow" },
];

export const MovieManagement: React.FC = () => {
  const { success, error: toastError } = useToast();

  // State danh sách & pagination
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(8);
  const [searchTerm, setSearchTerm] = useState("");
  const [selectedStatus, setSelectedStatus] = useState<MovieStatus | undefined>(
    undefined,
  );

  // TanStack Query
  const { data, isLoading } = useMovies({
    pageNumber,
    pageSize,
    search: searchTerm,
    statusFilter: selectedStatus !== undefined ? String(selectedStatus) : "all",
  });

  const createMutation = useCreateMovieMutation();
  const updateMutation = useUpdateMovieMutation();
  const updateReleaseMutation = useUpdateReleasePeriodMutation();
  const deleteMutation = useDeleteMovieMutation();

  const movies = data?.items ?? [];
  const totalItems = data?.totalItems ?? 0;
  const totalPages = data?.totalPages ?? 1;

  // Modal states
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingMovie, setEditingMovie] = useState<MovieDto | null>(null);

  const [isReleaseModalOpen, setIsReleaseModalOpen] = useState(false);
  const [selectedMovieForRelease, setSelectedMovieForRelease] =
    useState<MovieDto | null>(null);

  const [isDeleteDialogOpen, setIsDeleteDialogOpen] = useState(false);
  const [deletingMovie, setDeletingMovie] = useState<MovieDto | null>(null);

  // Handlers CRUD
  const handleOpenAdd = () => {
    setEditingMovie(null);
    setIsModalOpen(true);
  };

  const handleOpenEdit = (movie: MovieDto) => {
    setEditingMovie(movie);
    setIsModalOpen(true);
  };

  const handleOpenReleasePeriod = (movie: MovieDto) => {
    setSelectedMovieForRelease(movie);
    setIsReleaseModalOpen(true);
  };

  const handleOpenDelete = (movie: MovieDto) => {
    setDeletingMovie(movie);
    setIsDeleteDialogOpen(true);
  };

  const handleFormSubmit = async (formData: CreateMovieDto | UpdateMovieDto) => {
    try {
      if (editingMovie) {
        await updateMutation.mutateAsync({
          id: editingMovie.id,
          data: formData as UpdateMovieDto,
        });
        success("Cập nhật thông tin phim thành công!");
      } else {
        await createMutation.mutateAsync(formData as CreateMovieDto);
        success("Thêm phim mới thành công!");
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

  const handleUpdateReleasePeriodSubmit = async (
    id: string,
    formData: UpdateReleasePeriodDto,
  ) => {
    try {
      await updateReleaseMutation.mutateAsync({ id, data: formData });
      success("Cập nhật thời gian chiếu thành công!");
      setIsReleaseModalOpen(false);
    } catch (error) {
      toastError(
        getApiErrorMessage(error, "Không thể cập nhật thời gian chiếu."),
      );
    }
  };

  const handleDeleteConfirm = async (id: string) => {
    try {
      await deleteMutation.mutateAsync(id);
      success("Xóa phim thành công!");
      setIsDeleteDialogOpen(false);
    } catch (error) {
      toastError(
        getApiErrorMessage(
          error,
          "Không thể xóa phim này (có thể đã có vé liên quan).",
        ),
      );
    }
  };

  const renderStatusBadge = (status: MovieStatus) => {
    switch (status) {
      case "NowShowing":
        return (
          <span className="inline-flex items-center gap-1.5 rounded-full border border-emerald-500/20 bg-emerald-500/10 px-2.5 py-1 text-[11px] font-bold text-emerald-400">
            <span className="h-1.5 w-1.5 rounded-full bg-emerald-400 animate-pulse" />
            Đang chiếu
          </span>
        );
      case "Upcoming":
        return (
          <span className="inline-flex items-center gap-1.5 rounded-full border border-primary/20 bg-primary/10 px-2.5 py-1 text-[11px] font-bold text-primary">
            <span className="h-1.5 w-1.5 rounded-full bg-primary" />
            Sắp chiếu
          </span>
        );
      case "NoShow":
      default:
        return (
          <span className="inline-flex items-center gap-1.5 rounded-full border border-slate-500/20 bg-slate-500/10 px-2.5 py-1 text-[11px] font-bold text-slate-400">
            <span className="h-1.5 w-1.5 rounded-full bg-slate-400" />
            Ngừng chiếu
          </span>
        );
    }
  };

  return (
    <AdminLayout
      title="Quản lý Phim"
      subtitle="Quản lý danh mục phim, poster, đạo diễn, thể loại và lịch chiếu"
    >
      <div className="space-y-6">
        {/* Top Action & Search Bar */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-2xl">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            {/* Search input */}
            <div className="flex flex-1 flex-col gap-3 sm:flex-row sm:items-center max-w-xl">
              <div className="relative flex-1">
                <span className="material-symbols-outlined absolute left-3.5 top-1/2 -translate-y-1/2 text-lg text-slate-500">
                  search
                </span>
                <input
                  type="text"
                  value={searchTerm}
                  onChange={(e) => {
                    setSearchTerm(e.target.value);
                    setPageNumber(1);
                  }}
                  placeholder="Tìm kiếm phim theo tên, đạo diễn..."
                  className="w-full rounded-xl border border-white/10 bg-surface-container py-2.5 pl-10 pr-4 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              {/* Status filter dropdown */}
              <select
                value={selectedStatus || ""}
                onChange={(e) => {
                  setSelectedStatus(
                    (e.target.value as MovieStatus) || undefined,
                  );
                  setPageNumber(1);
                }}
                className="rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                {STATUS_FILTERS.map((s, idx) => (
                  <option
                    key={idx}
                    value={s.value || ""}
                    className="bg-[#1c2028]"
                  >
                    {s.label}
                  </option>
                ))}
              </select>
            </div>

            {/* Add movie button */}
            <button
              type="button"
              onClick={handleOpenAdd}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-primary-container px-5 py-2.5 text-xs font-bold text-on-primary shadow-lg shadow-primary/25 hover:brightness-110 active:scale-95 transition-all whitespace-nowrap"
            >
              <span className="material-symbols-outlined text-lg">add</span>
              <span>Thêm Phim Mới</span>
            </button>
          </div>
        </div>

        {/* Movies Data Table */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse min-w-[900px]">
              <thead className="border-b border-white/5 bg-white/[0.02]">
                <tr>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Phim & Đạo diễn
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Thể loại
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Thời lượng
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Thời gian chiếu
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
                      colSpan={6}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined animate-spin text-2xl text-primary">
                          progress_activity
                        </span>
                        <span>Đang tải danh sách phim...</span>
                      </div>
                    </td>
                  </tr>
                ) : movies.length === 0 ? (
                  <tr>
                    <td
                      colSpan={6}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined text-4xl text-slate-600">
                          movie_off
                        </span>
                        <p className="font-semibold text-slate-300">
                          Không tìm thấy phim nào
                        </p>
                        <p className="text-[11px] text-slate-500">
                          Thử thay đổi từ khóa tìm kiếm hoặc tạo phim mới.
                        </p>
                      </div>
                    </td>
                  </tr>
                ) : (
                  movies.map((movie) => (
                    <tr
                      key={movie.id}
                      className="group transition-colors hover:bg-white/[0.02]"
                    >
                      {/* Movie Info */}
                      <td className="px-6 py-4">
                        <div className="flex items-center gap-4">
                          <div className="h-16 w-11 flex-shrink-0 overflow-hidden rounded-lg bg-surface-container border border-white/5">
                            {movie.imageUrl ? (
                              <img
                                src={movie.imageUrl}
                                alt={movie.name}
                                className="h-full w-full object-cover group-hover:scale-105 transition-transform duration-300"
                                loading="lazy"
                              />
                            ) : (
                              <div className="flex h-full w-full items-center justify-center text-slate-600">
                                <span className="material-symbols-outlined text-lg">
                                  movie
                                </span>
                              </div>
                            )}
                          </div>
                          <div className="space-y-1">
                            <p className="font-headline font-bold text-on-surface group-hover:text-primary transition-colors line-clamp-1">
                              {movie.name}
                            </p>
                            <p className="text-[11px] text-on-surface-variant flex items-center gap-2">
                              <span>ĐD: {movie.director || "Chưa rõ"}</span>
                              {movie.studio && (
                                <>
                                  <span>•</span>
                                  <span>{movie.studio}</span>
                                </>
                              )}
                            </p>
                          </div>
                        </div>
                      </td>

                      {/* Genre */}
                      <td className="px-6 py-4">
                        <span className="rounded-md border border-white/10 bg-white/5 px-2.5 py-1 text-[11px] font-semibold text-slate-300">
                          {movie.genre}
                        </span>
                      </td>

                      {/* Duration */}
                      <td className="px-6 py-4 font-semibold text-slate-200">
                        {movie.duration} phút
                      </td>

                      {/* Release Period */}
                      <td className="px-6 py-4">
                        <div className="flex flex-col gap-0.5 text-[11px]">
                          <span className="font-semibold text-slate-300">
                            Khởi chiếu:{" "}
                            {movie.releaseDate
                              ? new Date(movie.releaseDate).toLocaleDateString(
                                  "vi-VN",
                                )
                              : "--"}
                          </span>
                          <span className="text-slate-500">
                            Kết thúc:{" "}
                            {movie.endDate
                              ? new Date(movie.endDate).toLocaleDateString(
                                  "vi-VN",
                                )
                              : "Chưa xác định"}
                          </span>
                        </div>
                      </td>

                      {/* Status */}
                      <td className="px-6 py-4">
                        {renderStatusBadge(movie.status)}
                      </td>

                      {/* Actions */}
                      <td className="px-6 py-4 text-right">
                        <div className="inline-flex items-center gap-1.5">
                          {/* Sửa thông tin */}
                          <button
                            type="button"
                            onClick={() => handleOpenEdit(movie)}
                            title="Chỉnh sửa phim"
                            className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-primary/50 hover:bg-primary/10 hover:text-primary"
                          >
                            <span className="material-symbols-outlined text-base">
                              edit
                            </span>
                          </button>

                          {/* Cập nhật lịch chiếu */}
                          <button
                            type="button"
                            onClick={() => handleOpenReleasePeriod(movie)}
                            title="Đổi thời gian khởi chiếu / kết thúc"
                            className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-secondary/50 hover:bg-secondary/10 hover:text-secondary"
                          >
                            <span className="material-symbols-outlined text-base">
                              date_range
                            </span>
                          </button>

                          {/* Xóa */}
                          <button
                            type="button"
                            onClick={() => handleOpenDelete(movie)}
                            title="Xóa phim"
                            className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/5 bg-white/5 text-red-400 transition-colors hover:border-red-500/50 hover:bg-red-500/10 hover:text-red-300"
                          >
                            <span className="material-symbols-outlined text-base">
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
              Hiển thị <strong className="text-white">{movies.length}</strong>{" "}
              trên tổng số <strong className="text-white">{totalItems}</strong>{" "}
              phim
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

      {/* Modals */}
      <MovieModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onSubmit={handleFormSubmit}
        initialData={editingMovie}
      />

      <UpdateReleasePeriodModal
        isOpen={isReleaseModalOpen}
        onClose={() => setIsReleaseModalOpen(false)}
        movie={selectedMovieForRelease}
        onSubmit={handleUpdateReleasePeriodSubmit}
      />

      <DeleteMovieDialog
        isOpen={isDeleteDialogOpen}
        onClose={() => setIsDeleteDialogOpen(false)}
        movie={deletingMovie}
        onConfirm={handleDeleteConfirm}
      />
    </AdminLayout>
  );
};

export default MovieManagement;
