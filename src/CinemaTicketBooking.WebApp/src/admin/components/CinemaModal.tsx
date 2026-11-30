import React, { useState, useEffect } from "react";
import type {
  CinemaDto,
  CreateCinemaDto,
  UpdateCinemaDto,
} from "../types/Cinema";
import { uploadCinemaImage } from "../apis/cinemaApi";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";

interface CinemaModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSubmit: (data: CreateCinemaDto | UpdateCinemaDto) => Promise<void>;
  initialData?: CinemaDto | null;
}

export const CinemaModal: React.FC<CinemaModalProps> = ({
  isOpen,
  onClose,
  onSubmit,
  initialData,
}) => {
  const { error: toastError } = useToast();
  const isEdit = Boolean(initialData);

  const [formData, setFormData] = useState({
    name: "",
    address: "",
    imageUrl: "",
  });

  const [isUploading, setIsUploading] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (initialData) {
      setFormData({
        name: initialData.name,
        address: initialData.address || "",
        imageUrl: initialData.imageUrl || "",
      });
    } else {
      setFormData({
        name: "",
        address: "",
        imageUrl: "",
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
      const url = await uploadCinemaImage(file);
      setFormData((prev) => ({ ...prev, imageUrl: url }));
    } catch (error) {
      toastError(
        getApiErrorMessage(
          error,
          "Không thể tải ảnh lên. Hãy thử lại hoặc nhập link URL.",
        ),
      );
    } finally {
      setIsUploading(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!formData.name.trim()) {
      toastError("Tên rạp không được để trống.");
      return;
    }

    if (!formData.address.trim()) {
      toastError("Địa chỉ rạp không được để trống.");
      return;
    }

    if (!formData.imageUrl.trim()) {
      toastError("Vui lòng tải ảnh lên hoặc nhập URL hình ảnh đại diện rạp.");
      return;
    }

    try {
      setIsSubmitting(true);
      await onSubmit({
        name: formData.name.trim(),
        address: formData.address.trim(),
        imageUrl: formData.imageUrl.trim(),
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
      <div className="relative w-full max-w-2xl rounded-3xl border border-white/10 bg-[#161a21] shadow-2xl my-8 overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-white/5 px-6 py-4">
          <div className="flex items-center gap-3">
            <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary/20 text-primary">
              <span className="material-symbols-outlined text-xl">
                {isEdit ? "edit" : "theater_comedy"}
              </span>
            </span>
            <div>
              <h3 className="font-headline text-lg font-bold text-on-surface">
                {isEdit ? "CẬP NHẬT RẠP CHIẾU" : "THÊM RẠP CHIẾU MỚI"}
              </h3>
              <p className="text-xs text-on-surface-variant">
                {isEdit
                  ? "Chỉnh sửa thông tin tên, địa chỉ và hình ảnh rạp"
                  : "Khởi tạo cụm rạp mới vào hệ thống Vicinema"}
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
        <form onSubmit={handleSubmit} className="p-6 space-y-5">
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            {/* Left side: Information */}
            <div className="space-y-4">
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-slate-300">
                  Tên rạp <span className="text-red-400">*</span>
                </label>
                <input
                  type="text"
                  required
                  value={formData.name}
                  onChange={(e) =>
                    setFormData({ ...formData, name: e.target.value })
                  }
                  placeholder="VD: Vicinema Landmark 81"
                  className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-slate-300">
                  Địa chỉ chi tiết <span className="text-red-400">*</span>
                </label>
                <textarea
                  rows={4}
                  required
                  value={formData.address}
                  onChange={(e) =>
                    setFormData({ ...formData, address: e.target.value })
                  }
                  placeholder="VD: Tầng B1, Vincom Landmark 81, 720A Điện Biên Phủ, Phường 22, Bình Thạnh, TP.HCM"
                  className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary resize-none"
                />
              </div>
            </div>

            {/* Right side: Media / Image */}
            <div className="space-y-4">
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-slate-300">
                  Hình ảnh URL <span className="text-red-400">*</span>
                </label>
                <input
                  type="url"
                  required
                  value={formData.imageUrl}
                  onChange={(e) =>
                    setFormData({ ...formData, imageUrl: e.target.value })
                  }
                  placeholder="https://..."
                  className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              {/* Upload Dropzone */}
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-slate-300">
                  Hoặc Tải file ảnh
                </label>

                <div className="relative flex flex-col items-center justify-center rounded-2xl border-2 border-dashed border-white/10 bg-surface-container/50 p-4 transition-colors hover:border-primary/50 min-h-[140px]">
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
                        alt="Preview"
                        className="h-28 w-28 rounded-xl object-cover border border-white/10 shadow-md"
                      />
                      <button
                        type="button"
                        onClick={(e) => {
                          e.stopPropagation();
                          setFormData((prev) => ({ ...prev, imageUrl: "" }));
                        }}
                        className="mt-2 text-[11px] text-red-400 hover:text-red-300 flex items-center gap-1"
                      >
                        <span className="material-symbols-outlined text-xs">delete</span>
                        Xóa ảnh
                      </button>
                    </div>
                  ) : (
                    <div className="flex flex-col items-center text-center">
                      <span className="material-symbols-outlined text-3xl text-slate-500 mb-1">
                        cloud_upload
                      </span>
                      <p className="text-xs font-semibold text-slate-300">
                        Kéo thả hoặc click chọn ảnh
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
                        Đang tải ảnh...
                      </span>
                    </div>
                  )}
                </div>
              </div>
            </div>
          </div>

          {/* Footer buttons */}
          <div className="flex items-center justify-end gap-3 pt-4 border-t border-white/5">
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
              <span>{isEdit ? "Cập nhật rạp" : "Tạo rạp mới"}</span>
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
