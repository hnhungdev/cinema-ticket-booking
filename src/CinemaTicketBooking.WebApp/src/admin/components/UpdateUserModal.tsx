import React, { useEffect, useState } from "react";
import type { SelectedRoleDto, UpdateUserDto, UserDto } from "../types/User";
import { useToast } from "../../shared/contexts/ToastContext";

interface UpdateUserModalProps {
  isOpen: boolean;
  user: UserDto | null;
  roles: SelectedRoleDto[];
  onClose: () => void;
  onSubmit: (userId: string, dto: UpdateUserDto) => Promise<void>;
}

export const UpdateUserModal: React.FC<UpdateUserModalProps> = ({
  isOpen,
  user,
  roles,
  onClose,
  onSubmit,
}) => {
  const { error: toastError } = useToast();

  const [fullName, setFullName] = useState("");
  const [roleId, setRoleId] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (user) {
      setFullName(user.fullName || "");
      const matchedRole = roles.find(
        (r) =>
          r.id === user.roleId ||
          r.name.toLowerCase() === user.role.toLowerCase(),
      );
      setRoleId(matchedRole ? matchedRole.id : roles[0]?.id || "");
    }
  }, [user, roles, isOpen]);

  if (!isOpen || !user) return null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!fullName.trim()) {
      toastError("Họ và tên không được để trống.");
      return;
    }
    if (!roleId) {
      toastError("Vui lòng chọn vai trò.");
      return;
    }

    try {
      setIsSubmitting(true);
      await onSubmit(user.id, {
        fullName: fullName.trim(),
        roleId,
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
      <div className="relative w-full max-w-md rounded-3xl border border-white/10 bg-[#161a21] shadow-2xl my-8 overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-white/5 px-6 py-4">
          <div className="flex items-center gap-3">
            <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary/20 text-primary">
              <span className="material-symbols-outlined text-xl">manage_accounts</span>
            </span>
            <div>
              <h3 className="font-headline text-lg font-bold text-on-surface">
                CẬP NHẬT TÀI KHOẢN
              </h3>
              <p className="text-xs text-on-surface-variant truncate max-w-[220px]">
                {user.email || user.userName}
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
        <form onSubmit={handleSubmit} className="p-6 space-y-4 text-xs">
          <div className="space-y-1.5">
            <label className="font-semibold text-slate-300">
              Họ và tên <span className="text-red-400">*</span>
            </label>
            <input
              type="text"
              required
              value={fullName}
              onChange={(e) => setFullName(e.target.value)}
              placeholder="Nhập họ và tên..."
              className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
            />
          </div>

          <div className="space-y-2 pt-2">
            <label className="font-semibold text-slate-300 block">
              Vai trò hệ thống <span className="text-red-400">*</span>
            </label>
            <div className="grid grid-cols-2 gap-2">
              {roles.map((r) => {
                const isSelected = roleId === r.id;
                return (
                  <label
                    key={r.id}
                    className={`flex items-center gap-2.5 p-3 rounded-xl border cursor-pointer transition-all ${
                      isSelected
                        ? "border-primary/50 bg-primary/10 text-primary font-bold"
                        : "border-white/5 bg-surface-container text-slate-300 hover:border-white/15"
                    }`}
                  >
                    <input
                      type="radio"
                      name="roleUpdateOption"
                      value={r.id}
                      checked={isSelected}
                      onChange={() => setRoleId(r.id)}
                      className="w-4 h-4 text-primary bg-surface-container border-white/20 focus:ring-primary"
                    />
                    <span className="text-xs">{r.name}</span>
                  </label>
                );
              })}
            </div>
          </div>

          {/* Footer buttons */}
          <div className="flex items-center justify-end gap-3 pt-4 border-t border-white/5">
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="rounded-xl border border-white/10 bg-white/5 px-4 py-2.5 text-xs font-bold text-slate-300 hover:bg-white/10 transition-colors disabled:opacity-40"
            >
              Hủy bỏ
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-primary-container px-6 py-2.5 text-xs font-bold text-on-primary shadow-lg shadow-primary/25 hover:brightness-110 active:scale-95 transition-all disabled:opacity-50"
            >
              {isSubmitting ? (
                <>
                  <span className="material-symbols-outlined animate-spin text-base">
                    progress_activity
                  </span>
                  <span>Đang lưu...</span>
                </>
              ) : (
                <>
                  <span className="material-symbols-outlined text-base">check</span>
                  <span>Lưu thay đổi</span>
                </>
              )}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
