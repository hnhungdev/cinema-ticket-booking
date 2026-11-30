import React, { useState } from "react";

interface DeleteConcessionDialogProps {
  isOpen: boolean;
  concessionName: string;
  onClose: () => void;
  onConfirm: () => Promise<void>;
}

export const DeleteConcessionDialog: React.FC<DeleteConcessionDialogProps> = ({
  isOpen,
  concessionName,
  onClose,
  onConfirm,
}) => {
  const [isDeleting, setIsDeleting] = useState(false);

  if (!isOpen) return null;

  const handleConfirm = async () => {
    try {
      setIsDeleting(true);
      await onConfirm();
      onClose();
    } finally {
      setIsDeleting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-950/80 backdrop-blur-md animate-in fade-in duration-200">
      <div className="w-full max-w-md rounded-3xl border border-white/10 bg-[#0e121a] p-6 shadow-2xl">
        <div className="flex items-center gap-3 text-red-400 mb-4">
          <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-red-500/10 border border-red-500/20">
            <span className="material-symbols-outlined text-2xl">warning</span>
          </div>
          <div>
            <h3 className="font-headline font-bold text-lg text-on-surface">
              Xác nhận xóa bắp nước
            </h3>
            <p className="text-xs text-on-surface-variant">
              Thao tác này không thể hoàn tác
            </p>
          </div>
        </div>

        <p className="text-xs text-slate-300 leading-relaxed mb-6">
          Bạn có chắc chắn muốn xóa dịch vụ{" "}
          <span className="font-bold text-white">"{concessionName}"</span> khỏi hệ thống không?
        </p>

        <div className="flex items-center justify-end gap-3">
          <button
            type="button"
            disabled={isDeleting}
            onClick={onClose}
            className="py-2.5 px-5 rounded-xl bg-white/5 text-slate-300 hover:bg-white/10 text-xs font-bold transition-all disabled:opacity-50"
          >
            Hủy bỏ
          </button>
          <button
            type="button"
            disabled={isDeleting}
            onClick={handleConfirm}
            className="py-2.5 px-6 rounded-xl bg-red-500 text-white text-xs font-bold hover:bg-red-600 shadow-[0_4px_15px_rgba(239,68,68,0.3)] transition-all flex items-center gap-2 disabled:opacity-50"
          >
            {isDeleting ? (
              <>
                <span className="inline-block w-3.5 h-3.5 border-2 border-white/20 border-t-white rounded-full animate-spin"></span>
                <span>Đang xóa...</span>
              </>
            ) : (
              <>
                <span className="material-symbols-outlined text-base">delete</span>
                <span>Xóa vĩnh viễn</span>
              </>
            )}
          </button>
        </div>
      </div>
    </div>
  );
};
