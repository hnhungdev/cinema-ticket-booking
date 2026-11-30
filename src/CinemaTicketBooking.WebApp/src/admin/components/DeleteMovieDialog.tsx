import React, { useState } from "react";
import type { MovieDto } from "../types/Movie";

interface DeleteMovieDialogProps {
  isOpen: boolean;
  onClose: () => void;
  movie: MovieDto | null;
  onConfirm: (id: string) => Promise<void>;
}

export const DeleteMovieDialog: React.FC<DeleteMovieDialogProps> = ({
  isOpen,
  onClose,
  movie,
  onConfirm,
}) => {
  const [isDeleting, setIsDeleting] = useState(false);

  if (!isOpen || !movie) return null;

  const handleDelete = async () => {
    try {
      setIsDeleting(true);
      await onConfirm(movie.id);
      onClose();
    } catch {
      // Handled in caller
    } finally {
      setIsDeleting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm">
      <div className="relative w-full max-w-md rounded-2xl border border-red-500/20 bg-[#161a21] p-6 shadow-2xl">
        <div className="flex items-start gap-4">
          <div className="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-xl bg-red-500/10 text-red-400">
            <span className="material-symbols-outlined text-2xl">
              warning
            </span>
          </div>
          <div>
            <h3 className="font-headline text-base font-bold text-on-surface">
              Xác nhận xóa phim?
            </h3>
            <p className="mt-1 text-xs text-on-surface-variant leading-relaxed">
              Bạn có chắc chắn muốn xóa phim{" "}
              <strong className="text-white">"{movie.name}"</strong> khỏi hệ
              thống không? Hành động này không thể hoàn tác nếu phim đã có suất
              chiếu hoặc vé liên quan.
            </p>
          </div>
        </div>

        <div className="mt-6 flex items-center justify-end gap-3 border-t border-white/5 pt-4">
          <button
            type="button"
            onClick={onClose}
            disabled={isDeleting}
            className="rounded-xl border border-white/10 px-4 py-2 text-xs font-semibold text-slate-300 hover:bg-white/5"
          >
            Hủy bỏ
          </button>
          <button
            type="button"
            onClick={handleDelete}
            disabled={isDeleting}
            className="rounded-xl bg-red-500 px-5 py-2 text-xs font-bold text-white shadow-lg shadow-red-500/20 hover:bg-red-600 active:scale-95 transition-all flex items-center gap-2"
          >
            {isDeleting && (
              <span className="material-symbols-outlined animate-spin text-sm">
                progress_activity
              </span>
            )}
            <span>Xóa phim</span>
          </button>
        </div>
      </div>
    </div>
  );
};
