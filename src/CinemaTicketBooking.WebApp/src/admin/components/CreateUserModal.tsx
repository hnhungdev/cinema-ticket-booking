import React, { useState } from "react";
import type { CreateUserDto, SelectedRoleDto } from "../types/User";
import { useToast } from "../../shared/contexts/ToastContext";

interface CreateUserModalProps {
  isOpen: boolean;
  onClose: () => void;
  roles: SelectedRoleDto[];
  onSubmit: (dto: CreateUserDto) => Promise<void>;
}

export const CreateUserModal: React.FC<CreateUserModalProps> = ({
  isOpen,
  onClose,
  roles,
  onSubmit,
}) => {
  const { error: toastError } = useToast();
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [roleId, setRoleId] = useState(roles[0]?.id || "");
  const [showPassword, setShowPassword] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  if (!isOpen) return null;

  const generateRandomPassword = () => {
    const chars =
      "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!~#$%^&*";
    let gen = "";
    for (let i = 0; i < 10; i++) {
      gen += chars.charAt(Math.floor(Math.random() * chars.length));
    }
    setPassword(gen);
    setShowPassword(true);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!fullName.trim()) {
      toastError("Họ và tên không được để trống.");
      return;
    }
    if (!email.trim()) {
      toastError("Email không được để trống.");
      return;
    }
    if (!password || password.length < 6) {
      toastError("Mật khẩu phải từ 6 ký tự trở lên.");
      return;
    }

    const selectedRole = roleId || roles[0]?.id;
    if (!selectedRole) {
      toastError("Vui lòng chọn vai trò.");
      return;
    }

    try {
      setIsSubmitting(true);
      await onSubmit({
        fullName: fullName.trim(),
        email: email.trim(),
        password,
        roleId: selectedRole,
      });
      onClose();
    } catch {
      // Handled in parent
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-sm overflow-y-auto">
      <div className="relative w-full max-w-lg rounded-3xl border border-white/10 bg-[#161a21] shadow-2xl my-8 overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-white/5 px-6 py-4">
          <div className="flex items-center gap-3">
            <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary/20 text-primary">
              <span className="material-symbols-outlined text-xl">person_add</span>
            </span>
            <div>
              <h3 className="font-headline text-lg font-bold text-on-surface">
                TẠO TÀI KHOẢN MỚI
              </h3>
              <p className="text-xs text-on-surface-variant">
                Cấp tài khoản và quyền truy cập vào hệ thống Vicinema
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
              placeholder="vd: Nguyễn Văn A"
              className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
            />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div className="space-y-1.5">
              <label className="font-semibold text-slate-300">
                Email <span className="text-red-400">*</span>
              </label>
              <input
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="vd: user@vicinema.vn"
                className="w-full rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>

            <div className="space-y-1.5">
              <div className="flex items-center justify-between">
                <label className="font-semibold text-slate-300">
                  Mật khẩu <span className="text-red-400">*</span>
                </label>
                <button
                  type="button"
                  onClick={generateRandomPassword}
                  className="text-[10px] text-primary hover:underline flex items-center gap-1 font-bold"
                >
                  <span className="material-symbols-outlined text-xs">autorenew</span>
                  Tạo ngẫu nhiên
                </button>
              </div>
              <div className="relative">
                <input
                  type={showPassword ? "text" : "password"}
                  required
                  minLength={6}
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="Tối thiểu 6 ký tự..."
                  className="w-full rounded-xl border border-white/10 bg-surface-container py-2.5 pl-3.5 pr-10 text-xs font-mono text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword(!showPassword)}
                  className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-white"
                >
                  <span className="material-symbols-outlined text-base">
                    {showPassword ? "visibility_off" : "visibility"}
                  </span>
                </button>
              </div>
            </div>
          </div>

          {/* Roles Selection */}
          <div className="space-y-2 pt-2">
            <label className="font-semibold text-slate-300 block">
              Vai trò hệ thống <span className="text-red-400">*</span>
            </label>
            <div className="grid grid-cols-2 gap-2">
              {roles.map((r) => {
                const isSelected = (roleId || roles[0]?.id) === r.id;
                return (
                  <label
                    key={r.id}
                    className={`flex items-center gap-2.5 p-3 rounded-xl border cursor-pointer transition-all ${isSelected
                        ? "border-primary/50 bg-primary/10 text-primary font-bold"
                        : "border-white/5 bg-surface-container text-slate-300 hover:border-white/15"
                      }`}
                  >
                    <input
                      type="radio"
                      name="roleOption"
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
                  <span>Đang tạo...</span>
                </>
              ) : (
                <>
                  <span className="material-symbols-outlined text-base">person_add</span>
                  <span>Tạo tài khoản</span>
                </>
              )}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};
