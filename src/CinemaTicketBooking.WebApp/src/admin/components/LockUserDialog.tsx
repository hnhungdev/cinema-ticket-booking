import React, { useState } from "react";
import type { UserDto } from "../types/User";

interface LockUserDialogProps {
  isOpen: boolean;
  user: UserDto | null;
  onClose: () => void;
  onConfirm: (user: UserDto) => Promise<void>;
}

export const LockUserDialog: React.FC<LockUserDialogProps> = ({
  isOpen,
  user,
  onClose,
  onConfirm,
}) => {
  const [isProcessing, setIsProcessing] = useState(false);

  if (!isOpen || !user) return null;

  const isLocking = !user.isLockedOut;
  const displayName = user.fullName || user.email || user.userName || "tài khoản này";

  const handleAction = async () => {
    try {
      setIsProcessing(true);
      await onConfirm(user);
      onClose();
    } catch {
      // Handled in caller
    } finally {
      setIsProcessing(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm animate-in fade-in duration-200">
      <div
        className={`relative w-full max-w-md rounded-2xl border bg-[#161a21] p-6 shadow-2xl ${
          isLocking ? "border-red-500/20" : "border-emerald-500/20"
        }`}
      >
        <div className="flex items-start gap-4">
          <div
            className={`flex h-11 w-11 flex-shrink-0 items-center justify-center rounded-xl ${
              isLocking
                ? "bg-red-500/10 text-red-400 border border-red-500/20"
                : "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20"
            }`}
          >
            <span className="material-symbols-outlined text-2xl">
              {isLocking ? "lock" : "lock_open"}
            </span>
          </div>

          <div>
            <h3 className="font-headline text-base font-bold text-on-surface">
              {isLocking ? "Xác nhận khóa tài khoản" : "Mở khóa tài khoản"}
            </h3>
            <p className="mt-1 text-xs text-on-surface-variant leading-relaxed">
              {isLocking ? (
                <>
                  Bạn có chắc chắn muốn khóa tài khoản{" "}
                  <strong className="text-white">"{displayName}"</strong> không?
                  Tài khoản bị khóa sẽ không thể đăng nhập hoặc thực hiện bất kỳ giao
                  dịch nào trên hệ thống.
                </>
              ) : (
                <>
                  Bạn có chắc chắn muốn mở khóa cho tài khoản{" "}
                  <strong className="text-white">"{displayName}"</strong> không? Sau
                  khi mở khóa, người dùng có thể đăng nhập lại vào hệ thống bình thường.
                </>
              )}
            </p>
          </div>
        </div>

        <div className="mt-6 flex items-center justify-end gap-3 border-t border-white/5 pt-4">
          <button
            type="button"
            onClick={onClose}
            disabled={isProcessing}
            className="rounded-xl border border-white/10 px-4 py-2 text-xs font-semibold text-slate-300 hover:bg-white/5 transition-colors disabled:opacity-40"
          >
            Hủy bỏ
          </button>
          <button
            type="button"
            onClick={handleAction}
            disabled={isProcessing}
            className={`rounded-xl px-5 py-2 text-xs font-bold text-white shadow-lg active:scale-95 transition-all flex items-center gap-2 disabled:opacity-50 ${
              isLocking
                ? "bg-red-500 hover:bg-red-600 shadow-red-500/20"
                : "bg-emerald-500 hover:bg-emerald-600 shadow-emerald-500/20"
            }`}
          >
            {isProcessing && (
              <span className="material-symbols-outlined animate-spin text-sm">
                progress_activity
              </span>
            )}
            <span>{isLocking ? "Khóa tài khoản" : "Mở khóa"}</span>
          </button>
        </div>
      </div>
    </div>
  );
};
