import React, { useState, useEffect } from "react";
import type {
  CreateMovieDto,
  MovieDto,
  MovieGenre,
  UpdateMovieDto,
} from "../types/Movie";
import { uploadMoviePoster } from "../apis/movieApi";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";

interface MovieModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSubmit: (data: CreateMovieDto | UpdateMovieDto) => Promise<void>;
  initialData?: MovieDto | null;
}

const GENRES: { label: string; value: MovieGenre }[] = [
  { label: "Hành động (Action)", value: "Action" },
  { label: "Hài hước (Comedy)", value: "Comedy" },
  { label: "Tâm lý (Drama)", value: "Drama" },
  { label: "Kinh dị (Horror)", value: "Horror" },
  { label: "Khoa học viễn tưởng (SciFi)", value: "SciFi" },
  { label: "Lãng mạn (Romance)", value: "Romance" },
  { label: "Giật gân (Thriller)", value: "Thriller" },
  { label: "Hoạt hình (Animation)", value: "Animation" },
  { label: "Tài liệu (Documentary)", value: "Documentary" },
  { label: "Kỳ ảo (Fantasy)", value: "Fantasy" },
  { label: "Tội phạm (Crime)", value: "Crime" },
];

export const MovieModal: React.FC<MovieModalProps> = ({
  isOpen,
  onClose,
  onSubmit,
  initialData,
}) => {
  const { error: toastError } = useToast();
  const isEdit = Boolean(initialData);

  const [formData, setFormData] = useState({
    name: "",
    description: "",
    imageUrl: "",
    studio: "",
    director: "",
    officialTrailerUrl: "",
    duration: 120,
    genre: "Action" as MovieGenre,
    releaseDate: new Date().toISOString().split("T")[0],
    endDate: "",
  });

  const [isUploading, setIsUploading] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (initialData) {
      setFormData({
        name: initialData.name,
        description: initialData.description || "",
        imageUrl: initialData.imageUrl || "",
        studio: initialData.studio || "",
        director: initialData.director || "",
        officialTrailerUrl: initialData.officialTrailerUrl || "",
        duration: initialData.duration || 120,
        genre: initialData.genre || "Action",
        releaseDate: initialData.releaseDate
          ? new Date(initialData.releaseDate).toISOString().split("T")[0]
          : "",
        endDate: initialData.endDate
          ? new Date(initialData.endDate).toISOString().split("T")[0]
          : "",
      });
    } else {
      setFormData({
        name: "",
        description: "",
        imageUrl: "",
        studio: "",
        director: "",
        officialTrailerUrl: "",
        duration: 120,
        genre: "Action",
        releaseDate: new Date().toISOString().split("T")[0],
        endDate: "",
      });
    }
  }, [initialData, isOpen]);

  if (!isOpen) return null;

  const handleFileUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    if (!file.type.startsWith("image/")) {
      toastError("Vui lòng chọn file hình ảnh hợp lệ (PNG, JPG, WebP).");
      return;
    }

    try {
      setIsUploading(true);
      const url = await uploadMoviePoster(file);
      setFormData((prev) => ({ ...prev, imageUrl: url }));
    } catch (error) {
      toastError(
        getApiErrorMessage(
          error,
          "Không thể upload ảnh, hãy thử lại hoặc nhập trực tiếp link URL.",
        ),
      );
    } finally {
      setIsUploading(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!formData.name.trim()) {
      toastError("Tên phim không được để trống.");
      return;
    }
    if (!formData.duration || formData.duration <= 0) {
      toastError("Thời lượng phim phải lớn hơn 0 phút.");
      return;
    }
    if (!formData.genre) {
      toastError("Vui lòng chọn thể loại phim.");
      return;
    }
    if (!formData.director.trim()) {
      toastError("Đạo diễn không được để trống.");
      return;
    }
    if (!formData.studio.trim()) {
      toastError("Hãng sản xuất / Studio không được để trống.");
      return;
    }
    if (!formData.imageUrl.trim()) {
      toastError("Vui lòng tải lên hoặc dán link Poster phim.");
      return;
    }
    if (!formData.description.trim()) {
      toastError("Nội dung mô tả tóm tắt không được để trống.");
      return;
    }

    if (!isEdit) {
      if (!formData.releaseDate) {
        toastError("Vui lòng chọn ngày khởi chiếu.");
        return;
      }
      if (formData.endDate && formData.endDate < formData.releaseDate) {
        toastError("Ngày kết thúc dự kiến phải sau hoặc bằng ngày khởi chiếu.");
        return;
      }
    }

    try {
      setIsSubmitting(true);
      if (isEdit) {
        const updatePayload: UpdateMovieDto = {
          name: formData.name.trim(),
          description: formData.description.trim(),
          imageUrl: formData.imageUrl.trim(),
          studio: formData.studio.trim(),
          director: formData.director.trim(),
          officialTrailerUrl: formData.officialTrailerUrl.trim() || null,
          duration: Number(formData.duration),
          genre: formData.genre,
        };
        await onSubmit(updatePayload);
      } else {
        const createPayload: CreateMovieDto = {
          name: formData.name.trim(),
          description: formData.description.trim(),
          imageUrl: formData.imageUrl.trim(),
          studio: formData.studio.trim(),
          director: formData.director.trim(),
          officialTrailerUrl: formData.officialTrailerUrl.trim() || null,
          duration: Number(formData.duration),
          genre: formData.genre,
          releaseDate: formData.releaseDate,
          endDate: formData.endDate ? formData.endDate : null,
        };
        await onSubmit(createPayload);
      }
      onClose();
    } catch {
      // Error handled in parent
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm overflow-y-auto">
      <div className="relative w-full max-w-3xl rounded-2xl border border-white/10 bg-[#161a21] shadow-2xl my-8">
        {/* Modal header */}
        <div className="flex items-center justify-between border-b border-white/5 px-6 py-4">
          <div className="flex items-center gap-3">
            <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-primary/20 text-primary">
              <span className="material-symbols-outlined text-lg">
                {isEdit ? "edit_document" : "movie"}
              </span>
            </span>
            <div>
              <h3 className="font-headline text-lg font-bold text-on-surface">
                {isEdit ? "Chỉnh sửa thông tin phim" : "Thêm phim mới"}
              </h3>
              <p className="text-xs text-on-surface-variant">
                {isEdit
                  ? "Cập nhật metadata và nội dung mô tả của phim"
                  : "Điền đầy đủ thông tin để khởi tạo phim trong hệ thống"}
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

        {/* Modal form */}
        <form
          onSubmit={handleSubmit}
          className="px-6 py-5 space-y-4 max-h-[75vh] overflow-y-auto"
        >
          {/* Row 1: Tên phim & Thời lượng */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div className="sm:col-span-2 space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Tên phim <span className="text-red-400">*</span>
              </label>
              <input
                type="text"
                required
                value={formData.name}
                onChange={(e) =>
                  setFormData({ ...formData, name: e.target.value })
                }
                placeholder="Nhập tên phim..."
                className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Thời lượng (phút) <span className="text-red-400">*</span>
              </label>
              <input
                type="number"
                min={1}
                required
                value={formData.duration}
                onChange={(e) =>
                  setFormData({ ...formData, duration: Number(e.target.value) })
                }
                className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>
          </div>

          {/* Row 2: Thể loại & Studio & Đạo diễn */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Thể loại <span className="text-red-400">*</span>
              </label>
              <select
                required
                value={formData.genre}
                onChange={(e) =>
                  setFormData({
                    ...formData,
                    genre: e.target.value as MovieGenre,
                  })
                }
                className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                {GENRES.map((g) => (
                  <option
                    key={g.value}
                    value={g.value}
                    className="bg-[#1c2028]"
                  >
                    {g.label}
                  </option>
                ))}
              </select>
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Đạo diễn <span className="text-red-400">*</span>
              </label>
              <input
                type="text"
                required
                value={formData.director}
                onChange={(e) =>
                  setFormData({ ...formData, director: e.target.value })
                }
                placeholder="Tên đạo diễn..."
                className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Hãng sản xuất / Studio <span className="text-red-400">*</span>
              </label>
              <input
                type="text"
                required
                value={formData.studio}
                onChange={(e) =>
                  setFormData({ ...formData, studio: e.target.value })
                }
                placeholder="VD: Warner Bros, Marvel..."
                className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>
          </div>

          {/* Row 3: Poster image URL & Upload file */}
          <div className="space-y-4 rounded-2xl border border-white/5 bg-white/[0.01] p-4">
            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Poster / Thumbnail URL <span className="text-red-400">*</span>
              </label>
              <input
                type="text"
                required
                value={formData.imageUrl}
                onChange={(e) =>
                  setFormData({ ...formData, imageUrl: e.target.value })
                }
                placeholder="Nhập đường dẫn URL ảnh (https://...)"
                className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300">
                Hoặc Tải file Poster
              </label>

              <div className="relative flex flex-col items-center justify-center rounded-2xl border-2 border-dashed border-white/10 bg-surface-container/50 p-4 transition-colors hover:border-primary/50 min-h-[160px]">
                <input
                  type="file"
                  accept="image/*"
                  onChange={handleFileUpload}
                  disabled={isUploading}
                  className="absolute inset-0 cursor-pointer opacity-0 z-10"
                />

                {formData.imageUrl ? (
                  <div className="relative z-20 flex flex-col items-center">
                    <img
                      src={formData.imageUrl}
                      alt="Poster preview"
                      className="h-36 w-24 rounded-xl object-cover border border-white/10 shadow-md"
                      onError={(e) => {
                        (e.target as HTMLElement).style.display = "none";
                      }}
                    />
                    <button
                      type="button"
                      onClick={(e) => {
                        e.stopPropagation();
                        setFormData((prev) => ({ ...prev, imageUrl: "" }));
                      }}
                      className="mt-2 text-[11px] text-red-400 hover:text-red-300 flex items-center gap-1"
                    >
                      <span className="material-symbols-outlined text-xs">
                        delete
                      </span>
                      Xóa ảnh
                    </button>
                  </div>
                ) : (
                  <div className="flex flex-col items-center text-center">
                    <span className="material-symbols-outlined text-3xl text-slate-500 mb-1">
                      cloud_upload
                    </span>
                    <p className="text-xs font-semibold text-slate-300">
                      Kéo thả hoặc click chọn poster phim
                    </p>
                    <p className="text-[10px] text-slate-500 mt-0.5">
                      PNG, JPG, WebP tối đa 5MB
                    </p>
                  </div>
                )}

                {isUploading && (
                  <div className="absolute inset-0 z-30 flex flex-col items-center justify-center rounded-2xl bg-black/70 backdrop-blur-sm">
                    <span className="material-symbols-outlined animate-spin text-2xl text-primary">
                      progress_activity
                    </span>
                    <span className="text-[10px] font-bold text-primary mt-1">
                      Đang tải poster lên...
                    </span>
                  </div>
                )}
              </div>
            </div>
          </div>

          {/* Row 4: Trailer URL */}
          <div className="space-y-1.5">
            <label className="text-xs font-semibold text-slate-300">
              Đường dẫn Trailer (Youtube Embed / Watch URL){" "}
              <span className="text-slate-500 font-normal">(Tùy chọn)</span>
            </label>
            <input
              type="text"
              value={formData.officialTrailerUrl}
              onChange={(e) =>
                setFormData({ ...formData, officialTrailerUrl: e.target.value })
              }
              placeholder="VD: https://www.youtube.com/watch?v=..."
              className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
            />
          </div>

          {/* Row 5: Ngày khởi chiếu & kết thúc (chỉ bắt buộc khi Tạo mới) */}
          {!isEdit && (
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-slate-300">
                  Ngày khởi chiếu <span className="text-red-400">*</span>
                </label>
                <input
                  type="date"
                  required
                  value={formData.releaseDate}
                  onChange={(e) =>
                    setFormData({ ...formData, releaseDate: e.target.value })
                  }
                  className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-slate-300">
                  Ngày kết thúc dự kiến{" "}
                  <span className="text-slate-500 font-normal">(Tùy chọn)</span>
                </label>
                <input
                  type="date"
                  min={formData.releaseDate || undefined}
                  value={formData.endDate}
                  onChange={(e) =>
                    setFormData({ ...formData, endDate: e.target.value })
                  }
                  className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>
            </div>
          )}

          {/* Row 6: Mô tả phim */}
          <div className="space-y-1.5">
            <label className="text-xs font-semibold text-slate-300">
              Nội dung mô tả tóm tắt <span className="text-red-400">*</span>
            </label>
            <textarea
              rows={3}
              required
              value={formData.description}
              onChange={(e) =>
                setFormData({ ...formData, description: e.target.value })
              }
              placeholder="Tóm tắt cốt truyện và các thông tin nổi bật..."
              className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
            />
          </div>

          {/* Modal footer */}
          <div className="flex items-center justify-end gap-3 pt-3 border-t border-white/5">
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="rounded-xl border border-white/10 px-4 py-2 text-xs font-semibold text-slate-300 hover:bg-white/5"
            >
              Hủy bỏ
            </button>
            <button
              type="submit"
              disabled={isSubmitting || isUploading}
              className="rounded-xl bg-gradient-to-r from-primary to-primary-container px-6 py-2 text-xs font-bold text-on-primary shadow-lg shadow-primary/20 hover:brightness-110 active:scale-95 transition-all flex items-center gap-2"
            >
              {isSubmitting && (
                <span className="material-symbols-outlined animate-spin text-sm">
                  progress_activity
                </span>
              )}
              <span>{isEdit ? "Lưu thay đổi" : "Tạo phim mới"}</span>
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
