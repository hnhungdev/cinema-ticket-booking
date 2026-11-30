import React, { useEffect, useMemo, useState } from "react";
import { AdminLayout } from "../components/AdminLayout";
import type { PermissionDto, PermissionGroupDto, RoleDto } from "../types/Role";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import { useRoles, useUpdateRolePermissionsMutation } from "../hooks/useRoles";

const PERMISSION_GROUP_NAMES: Record<string, string> = {
  dashboard: "Dashboard & Báo Cáo",
  movies: "Quản Lý Phim",
  cinemas: "Cụm Rạp",
  screens: "Phòng Chiếu",
  showtimes: "Suất Chiếu",
  pricing_policies: "Chính Sách Giá Vé",
  concessions: "Bắp Nước & Dịch Vụ",
  bookings: "Đơn Đặt Vé",
  customers: "Khách Hàng",
  users_system: "Hệ Thống & Tài Khoản",
};

export const RoleManagement: React.FC = () => {
  const { success, error: toastError } = useToast();

  const { data: roleData, isLoading } = useRoles();
  const updatePermissionsMutation = useUpdateRolePermissionsMutation();

  const [selectedRoleId, setSelectedRoleId] = useState<string>("");
  const [selectedPerms, setSelectedPerms] = useState<Set<string>>(new Set());
  const [permSearch, setPermSearch] = useState<string>("");

  // Sync initial selection
  useEffect(() => {
    if (roleData?.roles && roleData.roles.length > 0 && !selectedRoleId) {
      const initialRole = roleData.roles[0];
      setSelectedRoleId(initialRole.id);
      const mapped = roleData.rolePermissions[initialRole.id] || [];
      setSelectedPerms(new Set(mapped));
    }
  }, [roleData, selectedRoleId]);

  // Handle selecting a role
  const handleSelectRole = (role: RoleDto) => {
    setSelectedRoleId(role.id);
    const mapped = roleData?.rolePermissions[role.id] || [];
    setSelectedPerms(new Set(mapped));
  };

  const selectedRole = roleData?.roles.find((r) => r.id === selectedRoleId);
  const isSelectedRoleAdmin =
    selectedRole?.name.toLowerCase() === "admin" ||
    selectedRole?.name.toLowerCase() === "superadmin";

  const permissions = roleData?.permissions;

  // Group flat permissions by functional category
  const permissionGroups = useMemo<PermissionGroupDto[]>(() => {
    if (!permissions || !Array.isArray(permissions)) return [];

    const groupsMap = new Map<string, PermissionDto[]>();

    permissions.forEach((perm) => {
      const prefix = perm.name.split(".")[0] || "other";
      const groupTitle = PERMISSION_GROUP_NAMES[prefix] || "Quyền khác";
      if (!groupsMap.has(groupTitle)) {
        groupsMap.set(groupTitle, []);
      }
      groupsMap.get(groupTitle)!.push(perm);
    });

    return Array.from(groupsMap.entries()).map(([name, items]) => ({
      name,
      permissions: items,
    }));
  }, [permissions]);

  // Toggle single permission checkbox
  const handleTogglePerm = (permName: string) => {
    if (isSelectedRoleAdmin) return;

    setSelectedPerms((prev) => {
      const next = new Set(prev);
      if (next.has(permName)) {
        next.delete(permName);
      } else {
        next.add(permName);
      }
      return next;
    });
  };

  // Toggle group select-all checkbox
  const handleToggleGroup = (group: PermissionGroupDto) => {
    if (isSelectedRoleAdmin) return;

    const groupPermNames = group.permissions.map((p) => p.name);
    const isAllChecked = groupPermNames.every((name) =>
      selectedPerms.has(name),
    );

    setSelectedPerms((prev) => {
      const next = new Set(prev);
      if (isAllChecked) {
        groupPermNames.forEach((name) => next.delete(name));
      } else {
        groupPermNames.forEach((name) => next.add(name));
      }
      return next;
    });
  };

  // Save permissions
  const handleSave = async () => {
    if (!selectedRoleId || isSelectedRoleAdmin) return;

    try {
      const permissionNames = Array.from(selectedPerms);
      await updatePermissionsMutation.mutateAsync({
        roleId: selectedRoleId,
        permissionNames,
      });

      success(
        `Cập nhật phân quyền cho vai trò "${selectedRole?.displayName || selectedRole?.name}" thành công!`,
      );
    } catch (error) {
      toastError(
        getApiErrorMessage(error, "Lưu phân quyền thất bại, vui lòng thử lại."),
      );
    }
  };

  // Filter permission groups based on search term
  const filteredGroups = useMemo(() => {
    if (!permSearch.trim()) return permissionGroups;
    const s = permSearch.toLowerCase().trim();
    return permissionGroups
      .map((g) => {
        const matchedPerms = g.permissions.filter(
          (p) =>
            p.displayName.toLowerCase().includes(s) ||
            p.name.toLowerCase().includes(s),
        );
        if (matchedPerms.length === 0) return null;
        return { ...g, permissions: matchedPerms };
      })
      .filter((g): g is PermissionGroupDto => g !== null);
  }, [permissionGroups, permSearch]);

  return (
    <AdminLayout
      title="Phân Quyền Vai Trò (RBAC)"
      subtitle="Cấu hình ma trận quyền hạn truy cập (Access Control Policies) cho từng vai trò trong hệ thống"
    >
      <div className="space-y-6">
        {/* Main Grid: Left is Roles, Right is Permission Matrix */}
        <div className="grid grid-cols-1 xl:grid-cols-3 gap-6 items-start">
          {/* Left Column: Roles List */}
          <div className="xl:col-span-1 space-y-4">
            <div className="flex items-center justify-between px-1">
              <h3 className="text-xs font-bold text-slate-400 uppercase tracking-widest flex items-center gap-2">
                <span className="material-symbols-outlined text-base text-primary">
                  admin_panel_settings
                </span>
                Danh sách vai trò ({roleData?.roles.length || 0})
              </h3>
            </div>

            <div className="space-y-3">
              {isLoading ? (
                <div className="p-8 text-center text-xs text-slate-400 rounded-2xl border border-white/5 bg-[#161a21]">
                  <span className="material-symbols-outlined animate-spin text-2xl text-primary mb-2">
                    progress_activity
                  </span>
                  <p>Đang tải danh sách vai trò...</p>
                </div>
              ) : !roleData?.roles || roleData.roles.length === 0 ? (
                <div className="p-8 text-center text-xs text-slate-400 rounded-2xl border border-white/5 bg-[#161a21]">
                  Chưa có vai trò nào trong hệ thống.
                </div>
              ) : (
                roleData.roles.map((role) => {
                  const isSelected = role.id === selectedRoleId;
                  const isAdmin =
                    role.name.toLowerCase() === "admin" ||
                    role.name.toLowerCase() === "superadmin";

                  return (
                    <button
                      key={role.id}
                      type="button"
                      onClick={() => handleSelectRole(role)}
                      className={`w-full text-left p-5 rounded-2xl border transition-all flex items-center justify-between group ${
                        isSelected
                          ? "border-primary bg-primary/10 shadow-lg shadow-primary/15"
                          : "border-white/5 bg-[#161a21] hover:border-white/15 hover:bg-white/[0.03]"
                      }`}
                    >
                      <div className="space-y-1">
                        <div className="flex items-center gap-2.5">
                          <span
                            className={`w-2.5 h-2.5 rounded-full ${
                              isAdmin
                                ? "bg-red-500 shadow-[0_0_8px_#ef4444]"
                                : "bg-secondary shadow-[0_0_8px_#00f4fe]"
                            }`}
                          ></span>
                          <h4
                            className={`font-headline font-bold text-sm transition-colors ${
                              isSelected
                                ? "text-primary"
                                : "text-on-surface group-hover:text-primary"
                            }`}
                          >
                            {role.displayName || role.name}
                          </h4>
                        </div>
                        <p className="text-[11px] text-slate-500 font-mono pl-5">
                          Mã vai trò: {role.name}
                        </p>
                      </div>

                      {isAdmin ? (
                        <span className="text-[11px] font-bold px-3 py-1 rounded-full bg-red-500/10 border border-red-500/20 text-red-400 whitespace-nowrap">
                          Toàn quyền
                        </span>
                      ) : (
                        <span
                          className={`text-[11px] font-bold px-3 py-1 rounded-full border whitespace-nowrap ${
                            isSelected
                              ? "bg-primary/20 border-primary/40 text-primary"
                              : "bg-white/5 border-white/10 text-slate-300"
                          }`}
                        >
                          {role.permissionCount} Quyền
                        </span>
                      )}
                    </button>
                  );
                })
              )}
            </div>

            {/* Note box */}
            <div className="rounded-2xl border border-white/5 bg-[#161a21] p-4 text-xs text-slate-400 space-y-1.5">
              <p className="font-bold text-slate-300 flex items-center gap-1.5">
                <span className="material-symbols-outlined text-sm text-secondary">
                  info
                </span>
                Ghi chú chính sách:
              </p>
              <p className="leading-relaxed text-[11px]">
                Người dùng khi được gán vai trò tương ứng sẽ kế thừa toàn bộ các
                chính sách quyền hạn (Policy Claims) đã được chọn tại ma trận
                này.
              </p>
            </div>
          </div>

          {/* Right Column: Permission Matrix */}
          <div className="xl:col-span-2 space-y-4">
            <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl p-6 sm:p-8 space-y-6">
              {/* Header Info */}
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-white/5 pb-5">
                <div>
                  <h3 className="font-headline font-bold text-xl sm:text-2xl text-on-surface flex items-center gap-3">
                    <span className="w-3 h-3 rounded-full bg-secondary shadow-[0_0_10px_#00f4fe]"></span>
                    {selectedRole
                      ? selectedRole.displayName || selectedRole.name
                      : "Chọn vai trò"}
                  </h3>
                  <p className="text-xs text-on-surface-variant mt-1">
                    Cấu hình các Access Control Policy cho vai trò này trên hệ
                    thống.
                  </p>
                </div>

                {isSelectedRoleAdmin ? (
                  <div className="inline-flex items-center gap-2 text-xs font-semibold py-1.5 px-3.5 bg-red-500/10 border border-red-500/20 text-red-300 rounded-xl">
                    <span className="material-symbols-outlined text-base">
                      shield
                    </span>
                    <span>Admin mặc định sở hữu toàn quyền</span>
                  </div>
                ) : (
                  <div className="inline-flex items-center gap-2 text-xs font-semibold py-1.5 px-3.5 bg-secondary/10 border border-secondary/20 text-secondary rounded-xl">
                    <span className="material-symbols-outlined text-base">
                      verified_user
                    </span>
                    <span>Đang chọn {selectedPerms.size} quyền</span>
                  </div>
                )}
              </div>

              {/* Search Permissions */}
              <div className="relative">
                <span className="material-symbols-outlined absolute left-3.5 top-1/2 -translate-y-1/2 text-lg text-slate-500">
                  search
                </span>
                <input
                  type="text"
                  value={permSearch}
                  onChange={(e) => setPermSearch(e.target.value)}
                  placeholder="Tìm kiếm quyền hạn (theo tên, mã code)..."
                  className="w-full rounded-xl border border-white/10 bg-surface-container py-2.5 pl-10 pr-4 text-xs text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              {/* Permission Groups */}
              <div className="space-y-5">
                {isLoading ? (
                  <div className="py-12 text-center text-xs text-slate-400">
                    <span className="material-symbols-outlined animate-spin text-2xl text-primary mb-2">
                      progress_activity
                    </span>
                    <p>Đang tải danh sách quyền hạn...</p>
                  </div>
                ) : filteredGroups && filteredGroups.length > 0 ? (
                  filteredGroups.map((group, idx) => {
                    const groupPermNames = group.permissions.map((p) => p.name);
                    const isAllChecked =
                      groupPermNames.length > 0 &&
                      groupPermNames.every(
                        (name) =>
                          isSelectedRoleAdmin || selectedPerms.has(name),
                      );

                    return (
                      <div
                        key={idx}
                        className="p-5 rounded-2xl bg-white/[0.02] border border-white/5 space-y-4"
                      >
                        {/* Group Header */}
                        <div className="flex items-center justify-between pb-3 border-b border-white/5">
                          <div className="flex items-center gap-2.5">
                            <span className="w-2 h-2 rounded-full bg-primary shadow-[0_0_8px_rgba(97,180,254,0.6)]"></span>
                            <h4 className="text-xs font-bold text-slate-200 uppercase tracking-wider">
                              {group.name}
                            </h4>
                            <span className="text-[10px] px-2 py-0.5 rounded-full bg-white/5 text-slate-400 font-mono">
                              {group.permissions.length} quyền
                            </span>
                          </div>

                          {!isSelectedRoleAdmin && (
                            <button
                              type="button"
                              onClick={() => handleToggleGroup(group)}
                              className="text-xs text-slate-400 hover:text-secondary transition-colors font-medium flex items-center gap-1.5"
                            >
                              <span className="material-symbols-outlined text-sm">
                                {isAllChecked
                                  ? "check_box"
                                  : "check_box_outline_blank"}
                              </span>
                              <span>
                                {isAllChecked
                                  ? "Bỏ chọn tất cả"
                                  : "Chọn tất cả"}
                              </span>
                            </button>
                          )}
                        </div>

                        {/* Permission Checkbox Cards */}
                        <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                          {group.permissions.map((perm) => {
                            const isChecked =
                              isSelectedRoleAdmin ||
                              selectedPerms.has(perm.name);

                            return (
                              <label
                                key={perm.name}
                                onClick={(e) => {
                                  e.preventDefault();
                                  handleTogglePerm(perm.name);
                                }}
                                className={`flex items-start gap-3 p-3.5 rounded-xl border transition-all ${
                                  isSelectedRoleAdmin
                                    ? "opacity-75 cursor-not-allowed bg-surface-container border-white/5"
                                    : isChecked
                                      ? "border-primary/40 bg-primary/10 cursor-pointer"
                                      : "border-white/5 bg-surface-container/60 hover:border-white/15 hover:bg-surface-container cursor-pointer"
                                }`}
                              >
                                <input
                                  type="checkbox"
                                  checked={isChecked}
                                  disabled={isSelectedRoleAdmin}
                                  onChange={() => {}} // handled by label click
                                  className="mt-0.5 w-4 h-4 rounded text-primary bg-surface-container border-white/20 focus:ring-primary focus:ring-offset-0 pointer-events-none"
                                />
                                <div className="space-y-0.5">
                                  <span
                                    className={`text-xs font-semibold block ${
                                      isChecked
                                        ? "text-slate-100"
                                        : "text-slate-300"
                                    }`}
                                  >
                                    {perm.displayName}
                                  </span>
                                  <span className="text-[10px] text-slate-500 font-mono block">
                                    Mã: {perm.name}
                                  </span>
                                </div>
                              </label>
                            );
                          })}
                        </div>
                      </div>
                    );
                  })
                ) : (
                  <div className="py-8 text-center text-xs text-slate-400">
                    Không tìm thấy quyền hạn phù hợp với từ khóa tìm kiếm.
                  </div>
                )}
              </div>

              {/* Bottom Action Footer */}
              {!isSelectedRoleAdmin && (
                <div className="flex items-center justify-end pt-5 border-t border-white/5">
                  <button
                    type="button"
                    onClick={handleSave}
                    disabled={updatePermissionsMutation.isPending}
                    className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-primary-container px-6 py-2.5 text-xs font-bold text-on-primary shadow-lg shadow-primary/25 hover:brightness-110 active:scale-95 transition-all disabled:opacity-50"
                  >
                    {updatePermissionsMutation.isPending ? (
                      <>
                        <span className="material-symbols-outlined animate-spin text-base">
                          progress_activity
                        </span>
                        <span>Đang lưu phân quyền...</span>
                      </>
                    ) : (
                      <>
                        <span className="material-symbols-outlined text-base">
                          save
                        </span>
                        <span>Lưu thay đổi phân quyền</span>
                      </>
                    )}
                  </button>
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
    </AdminLayout>
  );
};

export default RoleManagement;
