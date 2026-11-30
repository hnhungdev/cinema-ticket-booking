import React from "react";
import { NavLink } from "react-router-dom";
import logo from "../../shared/assets/logo.png";
import { AdminPermissions, hasPermission } from "../../shared/auth/permissions";
import { useAuthStore } from "../../shared/stores/auth-store";

interface AdminSidebarProps {
  isOpen: boolean;
  onClose: () => void;
}

interface NavSection {
  title?: string;
  items: {
    label: string;
    to: string;
    icon: string;
    permission: string;
    badge?: string;
  }[];
}

const navSections: NavSection[] = [
  {
    title: "TỔNG QUAN",
    items: [
      {
        label: "Dashboard",
        to: "/admin/dashboard",
        icon: "dashboard",
        permission: AdminPermissions.dashboard,
      },
    ],
  },
  {
    title: "VẬN HÀNH & BÁN VÉ",
    items: [
      {
        label: "Đặt Vé & Soát Vé QR",
        to: "/admin/bookings",
        icon: "confirmation_number",
        permission: AdminPermissions.bookings,
      },
    ],
  },
  {
    title: "QUẢN LÝ PHIM & RẠP",
    items: [
      {
        label: "Quản lý Phim",
        to: "/admin/movies",
        icon: "movie",
        permission: AdminPermissions.movies,
      },
      {
        label: "Cụm Rạp",
        to: "/admin/cinemas",
        icon: "theater_comedy",
        permission: AdminPermissions.cinemas,
      },
      {
        label: "Phòng Chiếu",
        to: "/admin/screens",
        icon: "tv_gen",
        permission: AdminPermissions.screens,
      },
    ],
  },
  {
    title: "SUẤT CHIẾU & GIÁ",
    items: [
      {
        label: "Suất Chiếu",
        to: "/admin/showtimes",
        icon: "calendar_month",
        permission: AdminPermissions.showtimes,
      },
      {
        label: "Bảng Giá Vé",
        to: "/admin/pricing",
        icon: "payments",
        permission: AdminPermissions.pricing,
      },
      {
        label: "Combo Bắp Nước",
        to: "/admin/concessions",
        icon: "fastfood",
        permission: AdminPermissions.concessions,
      },
    ],
  },
  {
    title: "HỆ THỐNG",
    items: [
      {
        label: "Người Dùng",
        to: "/admin/users",
        icon: "group",
        permission: AdminPermissions.users,
      },
      {
        label: "Phân Quyền (RBAC)",
        to: "/admin/roles",
        icon: "admin_panel_settings",
        permission: AdminPermissions.roles,
      },
    ],
  },
];

export const AdminSidebar: React.FC<AdminSidebarProps> = ({
  isOpen,
  onClose,
}) => {
  const permissions = useAuthStore((state) => state.user?.permissions);

  return (
    <>
      {/* Backdrop for mobile */}
      {isOpen && (
        <div
          className="fixed inset-0 z-40 bg-black/60 backdrop-blur-sm lg:hidden"
          onClick={onClose}
        />
      )}

      {/* Sidebar container */}
      <aside
        className={`fixed inset-y-0 left-0 z-50 flex w-72 flex-col border-r border-white/5 bg-[#0e121a] transition-transform duration-300 ease-in-out lg:static lg:translate-x-0 ${
          isOpen ? "translate-x-0" : "-translate-x-full"
        }`}
      >
        {/* Brand header */}
        <div className="flex h-16 items-center justify-between border-b border-white/5 px-6">
          <div className="flex items-center gap-3">
            <img src={logo} alt="Vicinema" className="h-8 w-auto" />
            <div className="flex flex-col">
              <span className="font-headline text-lg font-black tracking-wider text-primary">
                VICINEMA
              </span>
              <span className="text-[10px] font-bold tracking-[0.2em] text-secondary">
                ADMIN PORTAL
              </span>
            </div>
          </div>
          <button
            type="button"
            className="flex h-8 w-8 items-center justify-center rounded-lg text-slate-400 hover:bg-white/5 hover:text-white lg:hidden"
            onClick={onClose}
          >
            <span className="material-symbols-outlined text-xl">close</span>
          </button>
        </div>

        {/* Navigation list */}
        <div className="flex-1 overflow-y-auto px-4 py-5 scrollbar-thin scrollbar-thumb-white/10">
          <div className="space-y-6">
            {navSections.map((section) => {
              const items = section.items.filter((item) =>
                hasPermission(permissions, item.permission),
              );

              if (items.length === 0) return null;

              return (
                <div key={section.title}>
                  {section.title && (
                    <p className="px-3 pb-2 text-[10px] font-bold tracking-[0.2em] text-on-surface-variant/60">
                      {section.title}
                    </p>
                  )}
                  <div className="space-y-1">
                    {items.map((item) => (
                      <NavLink
                        key={item.to}
                        to={item.to}
                        onClick={() => onClose()}
                        className={({ isActive }) =>
                          `group flex items-center justify-between rounded-xl px-3.5 py-2.5 text-xs font-semibold transition-all ${
                            isActive
                              ? "bg-primary/10 text-primary shadow-[inset_0_0_12px_rgba(97,180,254,0.15)] border border-primary/20"
                              : "text-slate-400 hover:bg-white/5 hover:text-on-surface border border-transparent"
                          }`
                        }
                      >
                        {({ isActive }) => (
                          <>
                            <div className="flex items-center gap-3">
                              <span
                                className={`material-symbols-outlined text-xl transition-colors ${
                                  isActive
                                    ? "text-primary"
                                    : "text-slate-500 group-hover:text-slate-300"
                                }`}
                              >
                                {item.icon}
                              </span>
                              <span>{item.label}</span>
                            </div>
                            {item.badge && (
                              <span className="rounded-full bg-secondary/20 px-2 py-0.5 text-[10px] font-bold text-secondary">
                                {item.badge}
                              </span>
                            )}
                          </>
                        )}
                      </NavLink>
                    ))}
                  </div>
                </div>
              );
            })}
          </div>
        </div>

        {/* Back to Client Web button */}
        <div className="border-t border-white/5 p-4">
          <NavLink
            to="/movies"
            className="flex items-center gap-3 rounded-xl border border-white/10 bg-surface-container-high px-4 py-2.5 text-xs font-semibold text-slate-300 transition-all hover:border-secondary/40 hover:text-secondary"
          >
            <span className="material-symbols-outlined text-lg">storefront</span>
            <span>Về trang đặt vé</span>
          </NavLink>
        </div>
      </aside>
    </>
  );
};
