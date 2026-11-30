import React, { useState } from "react";
import { AdminLayout } from "../components/AdminLayout";
import { CreateUserModal } from "../components/CreateUserModal";
import { UpdateUserModal } from "../components/UpdateUserModal";
import { ResetPasswordModal } from "../components/ResetPasswordModal";
import { LockUserDialog } from "../components/LockUserDialog";
import type {
  CreateUserDto,
  ResetPasswordDto,
  UpdateUserDto,
  UserDto,
} from "../types/User";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import {
  useUsers,
  useAvailableRoles,
  useCreateUserMutation,
  useUpdateUserMutation,
  useLockUserMutation,
  useUnlockUserMutation,
  useResetPasswordMutation,
} from "../hooks/useUsers";

export const UserManagement: React.FC = () => {
  const { success, error: toastError } = useToast();

  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);

  // Filters
  const [searchTerm, setSearchTerm] = useState("");
  const [selectedRole, setSelectedRole] = useState("all");
  const [selectedStatus, setSelectedStatus] = useState<"all" | "active" | "locked">(
    "all",
  );

  // TanStack Query
  const { data: rolesData } = useAvailableRoles();
  const roles = rolesData ?? [];

  const { data, isLoading } = useUsers({
    pageNumber,
    pageSize,
    search: searchTerm,
    roleFilter: selectedRole,
    statusFilter: selectedStatus,
  });

  const createUserMutation = useCreateUserMutation();
  const updateUserMutation = useUpdateUserMutation();
  const lockMutation = useLockUserMutation();
  const unlockMutation = useUnlockUserMutation();
  const resetPasswordMutation = useResetPasswordMutation();

  const users = data?.items ?? [];
  const totalItems = data?.totalItems ?? 0;
  const totalPages = data?.totalPages ?? 1;

  // Modals state
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
  const [editingUser, setEditingUser] = useState<UserDto | null>(null);
  const [resettingUser, setResettingUser] = useState<UserDto | null>(null);
  const [lockingUser, setLockingUser] = useState<UserDto | null>(null);

  // Handle Create User
  const handleCreateSubmit = async (dto: CreateUserDto) => {
    try {
      await createUserMutation.mutateAsync(dto);
      success("Tạo tài khoản mới thành công!");
      setIsCreateModalOpen(false);
    } catch (error) {
      toastError(getApiErrorMessage(error, "Tạo tài khoản thất bại."));
    }
  };

  // Handle Update User
  const handleUpdateSubmit = async (userId: string, dto: UpdateUserDto) => {
    try {
      await updateUserMutation.mutateAsync({ id: userId, data: dto });
      success("Cập nhật thông tin tài khoản thành công!");
      setEditingUser(null);
    } catch (error) {
      toastError(getApiErrorMessage(error, "Cập nhật tài khoản thất bại."));
    }
  };

  // Handle Reset Password
  const handleResetPasswordSubmit = async (
    userId: string,
    dto: ResetPasswordDto,
  ) => {
    try {
      await resetPasswordMutation.mutateAsync({ id: userId, data: dto });
      success("Đặt lại mật khẩu thành công!");
      setResettingUser(null);
    } catch (error) {
      toastError(getApiErrorMessage(error, "Đặt lại mật khẩu thất bại."));
    }
  };

  // Handle Lock / Unlock
  const handleToggleLock = async (user: UserDto) => {
    const isLocking = !user.isLockedOut;
    try {
      if (isLocking) {
        await lockMutation.mutateAsync(user.id);
        success(`Đã khóa tài khoản "${user.fullName || user.email}"`);
      } else {
        await unlockMutation.mutateAsync(user.id);
        success(`Đã mở khóa tài khoản "${user.fullName || user.email}"`);
      }
      setLockingUser(null);
    } catch (error) {
      toastError(
        getApiErrorMessage(
          error,
          "Không thể thay đổi trạng thái khóa của tài khoản.",
        ),
      );
    }
  };

  // Role Badge Formatter
  const renderRoleBadge = (role: string) => {
    const r = role.toLowerCase();
    if (r.includes("superadmin")) {
      return (
        <span className="px-2.5 py-1 rounded-md bg-purple-500/10 border border-purple-500/25 text-purple-300 font-bold text-[10px] uppercase tracking-wider">
          SuperAdmin
        </span>
      );
    }
    if (r.includes("admin")) {
      return (
        <span className="px-2.5 py-1 rounded-md bg-primary/10 border border-primary/25 text-primary font-bold text-[10px] uppercase tracking-wider">
          Admin
        </span>
      );
    }
    if (r.includes("manager")) {
      return (
        <span className="px-2.5 py-1 rounded-md bg-amber-500/10 border border-amber-500/25 text-amber-300 font-bold text-[10px] uppercase tracking-wider">
          Manager
        </span>
      );
    }
    if (r.includes("staff")) {
      return (
        <span className="px-2.5 py-1 rounded-md bg-secondary/10 border border-secondary/25 text-secondary font-bold text-[10px] uppercase tracking-wider">
          Staff
        </span>
      );
    }
    return (
      <span className="px-2.5 py-1 rounded-md bg-white/5 border border-white/10 text-slate-300 font-medium text-[10px] uppercase tracking-wider">
        Khách hàng
      </span>
    );
  };

  const handleResetFilters = () => {
    setSearchTerm("");
    setSelectedRole("all");
    setSelectedStatus("all");
    setPageNumber(1);
  };

  return (
    <AdminLayout
      title="Quản lý Người Dùng"
      subtitle="Quản lý danh sách tài khoản, phân quyền vai trò và trạng thái hoạt động trên toàn hệ thống"
    >
      <div className="space-y-6">
        {/* Filter and Action Bar */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-2xl">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            {/* Search & Filters */}
            <div className="flex flex-1 flex-wrap items-center gap-3">
              {/* Search input */}
              <div className="relative flex-1 min-w-[200px]">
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
                  placeholder="Tìm tên, email, username..."
                  className="w-full rounded-xl border border-white/10 bg-surface-container py-2.5 pl-10 pr-4 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              {/* Role Filter */}
              <select
                value={selectedRole}
                onChange={(e) => {
                  setSelectedRole(e.target.value);
                  setPageNumber(1);
                }}
                className="rounded-xl border border-white/10 bg-surface-container px-3.5 py-2.5 text-xs text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="all" className="bg-[#1c2028]">
                  Tất cả vai trò
                </option>
                {roles.map((r) => (
                  <option key={r.id} value={r.name} className="bg-[#1c2028]">
                    {r.name}
                  </option>
                ))}
              </select>

              {/* Status Filter */}
              <select
                value={selectedStatus}
                onChange={(e) => {
                  setSelectedStatus(
                    e.target.value as "all" | "active" | "locked",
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
                <option value="locked" className="bg-[#1c2028]">
                  Bị khóa
                </option>
              </select>

              {/* Reset Filter Button */}
              {(searchTerm || selectedRole !== "all" || selectedStatus !== "all") && (
                <button
                  type="button"
                  onClick={handleResetFilters}
                  className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-400 hover:bg-white/10 hover:text-white transition-all"
                  title="Đặt lại bộ lọc"
                >
                  <span className="material-symbols-outlined text-base">
                    restart_alt
                  </span>
                </button>
              )}
            </div>

            {/* Create Account Button */}
            <button
              type="button"
              onClick={() => setIsCreateModalOpen(true)}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-primary-container px-5 py-2.5 text-xs font-bold text-on-primary shadow-lg shadow-primary/25 hover:brightness-110 active:scale-95 transition-all whitespace-nowrap"
            >
              <span className="material-symbols-outlined text-lg">person_add</span>
              <span>Tạo Tài Khoản</span>
            </button>
          </div>
        </div>

        {/* Users Table */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse min-w-[850px]">
              <thead className="border-b border-white/5 bg-white/[0.02]">
                <tr>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Tài khoản
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Số điện thoại
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Vai trò
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-center">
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
                      colSpan={6}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined animate-spin text-2xl text-primary">
                          progress_activity
                        </span>
                        <span>Đang tải danh sách tài khoản...</span>
                      </div>
                    </td>
                  </tr>
                ) : users.length === 0 ? (
                  <tr>
                    <td
                      colSpan={6}
                      className="px-6 py-12 text-center text-slate-400"
                    >
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined text-4xl text-slate-600">
                          group_off
                        </span>
                        <p className="font-semibold text-slate-300">
                          Không tìm thấy tài khoản người dùng
                        </p>
                        <p className="text-[11px] text-slate-500">
                          Hãy thử tìm kiếm với từ khóa khác hoặc tạo tài khoản mới.
                        </p>
                      </div>
                    </td>
                  </tr>
                ) : (
                  users.map((u) => {
                    const firstLetter = u.fullName
                      ? u.fullName[0].toUpperCase()
                      : u.email
                        ? u.email[0].toUpperCase()
                        : "U";

                    return (
                      <tr
                        key={u.id}
                        className="group transition-colors hover:bg-white/[0.02]"
                      >
                        {/* Account & Avatar */}
                        <td className="px-6 py-4">
                          <div className="flex items-center gap-3.5">
                            <div className="relative">
                              <div className="w-11 h-11 rounded-2xl bg-gradient-to-br from-secondary/20 to-primary/20 flex items-center justify-center border border-secondary/20 text-secondary font-black text-base shadow-sm">
                                {firstLetter}
                              </div>
                              {u.isLockedOut && (
                                <div className="absolute -top-1 -right-1 w-4 h-4 bg-red-500 rounded-full border-2 border-[#161a21] flex items-center justify-center shadow-md">
                                  <span className="material-symbols-outlined text-[10px] text-white font-bold">
                                    lock
                                  </span>
                                </div>
                              )}
                            </div>
                            <div>
                              <p className="font-headline font-bold text-on-surface group-hover:text-primary transition-colors text-xs sm:text-sm">
                                {u.fullName || "Chưa cập nhật tên"}
                              </p>
                              <p className="text-[11px] text-slate-500 font-mono">
                                {u.email || u.userName}
                              </p>
                            </div>
                          </div>
                        </td>

                        {/* Phone number */}
                        <td className="px-6 py-4 text-on-surface-variant font-mono text-xs">
                          {u.phoneNumber || "---"}
                        </td>

                        {/* Role */}
                        <td className="px-6 py-4">{renderRoleBadge(u.role)}</td>

                        {/* Status */}
                        <td className="px-6 py-4 text-center">
                          {u.isLockedOut ? (
                            <span className="inline-flex items-center gap-1.5 rounded-full border border-red-500/20 bg-red-500/10 px-2.5 py-1 text-[11px] font-bold text-red-400">
                              <span className="material-symbols-outlined text-sm">
                                lock
                              </span>
                              Bị khóa
                            </span>
                          ) : (
                            <span className="inline-flex items-center gap-1.5 rounded-full border border-emerald-500/20 bg-emerald-500/10 px-2.5 py-1 text-[11px] font-bold text-emerald-400">
                              <span className="material-symbols-outlined text-sm">
                                check_circle
                              </span>
                              Hoạt động
                            </span>
                          )}
                        </td>

                        {/* CreatedAt */}
                        <td className="px-6 py-4 text-on-surface-variant font-mono">
                          {new Date(u.createdAt).toLocaleDateString("vi-VN", {
                            day: "2-digit",
                            month: "2-digit",
                            year: "numeric",
                          })}
                        </td>

                        {/* Actions */}
                        <td className="px-6 py-4 text-right">
                          <div className="inline-flex items-center gap-2">
                            {/* Chỉnh sửa thông tin */}
                            <button
                              type="button"
                              onClick={() => setEditingUser(u)}
                              title="Chỉnh sửa thông tin & vai trò"
                              className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-primary/50 hover:bg-primary/10 hover:text-primary"
                            >
                              <span className="material-symbols-outlined text-lg">
                                edit
                              </span>
                            </button>

                            {/* Đặt lại mật khẩu */}
                            <button
                              type="button"
                              onClick={() => setResettingUser(u)}
                              title="Đặt lại mật khẩu"
                              className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 text-slate-300 transition-colors hover:border-amber-400/50 hover:bg-amber-400/10 hover:text-amber-400"
                            >
                              <span className="material-symbols-outlined text-lg">
                                password
                              </span>
                            </button>

                            {/* Khóa / Mở khóa tài khoản */}
                            <button
                              type="button"
                              onClick={() => setLockingUser(u)}
                              disabled={
                                (lockMutation.isPending &&
                                  lockMutation.variables === u.id) ||
                                (unlockMutation.isPending &&
                                  unlockMutation.variables === u.id)
                              }
                              title={
                                u.isLockedOut
                                  ? "Mở khóa tài khoản này"
                                  : "Khóa tài khoản này"
                              }
                              className={`flex h-9 w-9 items-center justify-center rounded-xl border border-white/5 bg-white/5 transition-all ${
                                u.isLockedOut
                                  ? "text-emerald-400 hover:border-emerald-500/50 hover:bg-emerald-500/10"
                                  : "text-slate-400 hover:border-red-500/50 hover:bg-red-500/10 hover:text-red-400"
                              }`}
                            >
                              {(lockMutation.isPending &&
                                lockMutation.variables === u.id) ||
                              (unlockMutation.isPending &&
                                unlockMutation.variables === u.id) ? (
                                <span className="material-symbols-outlined animate-spin text-base">
                                  progress_activity
                                </span>
                              ) : (
                                <span className="material-symbols-outlined text-lg">
                                  {u.isLockedOut ? "lock_open" : "lock"}
                                </span>
                              )}
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>

          {/* Pagination bar */}
          <div className="flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-white/5 px-6 py-4 text-xs text-on-surface-variant">
            <div>
              Hiển thị <strong className="text-white">{users.length}</strong> trên
              tổng số <strong className="text-white">{totalItems}</strong> tài khoản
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

      {/* Modal Tạo Tài Khoản Mới */}
      <CreateUserModal
        isOpen={isCreateModalOpen}
        roles={roles}
        onClose={() => setIsCreateModalOpen(false)}
        onSubmit={handleCreateSubmit}
      />

      {/* Modal Chỉnh Sửa Tài Khoản */}
      <UpdateUserModal
        isOpen={!!editingUser}
        user={editingUser}
        roles={roles}
        onClose={() => setEditingUser(null)}
        onSubmit={handleUpdateSubmit}
      />

      {/* Modal Đặt Lại Mật Khẩu */}
      <ResetPasswordModal
        isOpen={!!resettingUser}
        user={resettingUser}
        onClose={() => setResettingUser(null)}
        onSubmit={handleResetPasswordSubmit}
      />

      {/* Dialog Khóa / Mở Khóa Tài Khoản */}
      <LockUserDialog
        isOpen={!!lockingUser}
        user={lockingUser}
        onClose={() => setLockingUser(null)}
        onConfirm={handleToggleLock}
      />
    </AdminLayout>
  );
};

export default UserManagement;
