import React, { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuthStore } from "../../shared/stores/auth-store";
import { logout } from "../../shared/apis/authApi";

interface AdminHeaderProps {
  onToggleSidebar: () => void;
  title?: string;
  subtitle?: string;
}

export const AdminHeader: React.FC<AdminHeaderProps> = ({
  onToggleSidebar,
  title = "Quản lý hệ thống",
  subtitle,
}) => {
  const navigate = useNavigate();
  const user = useAuthStore((state) => state.user);
  const logoutStore = useAuthStore((state) => state.logout);
  const [isProfileOpen, setIsProfileOpen] = useState(false);
  const [isLoggingOut, setIsLoggingOut] = useState(false);

  const handleLogout = async () => {
    if (isLoggingOut) return;
    setIsLoggingOut(true);
    try {
      await logout();
    } catch {
      // ignore
    } finally {
      logoutStore();
      setIsProfileOpen(false);
      navigate("/movies");
    }
  };

  return (
    <header className="sticky top-0 z-30 flex h-16 w-full items-center justify-between border-b border-white/5 bg-[#0e121a]/90 px-6 backdrop-blur-md">
      {/* Left side: toggle button & breadcrumb */}
      <div className="flex items-center gap-4">
        <button
          type="button"
          onClick={onToggleSidebar}
          className="flex h-9 w-9 items-center justify-center rounded-lg border border-white/5 bg-surface-container text-slate-300 transition-colors hover:border-white/20 hover:text-white"
          aria-label="Toggle Menu"
        >
          <span className="material-symbols-outlined text-xl">menu</span>
        </button>

        <div className="flex flex-col">
          <h1 className="font-headline text-base font-bold text-on-surface sm:text-lg">
            {title}
          </h1>
          {subtitle && (
            <p className="text-[11px] text-on-surface-variant">{subtitle}</p>
          )}
        </div>
      </div>

      {/* Right side: quick stats / user profile */}
      <div className="flex items-center gap-3">
        {/* User dropdown */}
        <div className="relative">
          <button
            type="button"
            onClick={() => setIsProfileOpen((prev) => !prev)}
            className="flex items-center gap-3 rounded-xl border border-white/5 bg-surface-container px-3 py-1.5 transition-all hover:border-white/20"
          >
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/20 text-xs font-bold text-primary">
              {user?.fullName ? user.fullName.charAt(0).toUpperCase() : "A"}
            </div>
            <div className="hidden text-left sm:block">
              <p className="text-xs font-semibold text-on-surface leading-tight">
                {user?.fullName || "Quản trị viên"}
              </p>
              <p className="text-[10px] text-primary font-medium">
                {user?.roles}
              </p>
            </div>
            <span className="material-symbols-outlined text-sm text-slate-400">
              arrow_drop_down
            </span>
          </button>

          {isProfileOpen && (
            <div className="absolute right-0 mt-2 w-56 rounded-xl border border-white/10 bg-[#161a21] py-2 shadow-2xl backdrop-blur-xl z-50">
              <div className="border-b border-white/5 px-4 py-2">
                <p className="text-xs font-bold text-on-surface truncate">
                  {user?.fullName || "Admin"}
                </p>
                <p className="text-[11px] text-on-surface-variant truncate">
                  {user?.email || "admin@vicinema.vn"}
                </p>
              </div>

              <div className="py-1">
                <button
                  type="button"
                  onClick={() => {
                    setIsProfileOpen(false);
                    navigate("/profile");
                  }}
                  className="flex w-full items-center gap-3 px-4 py-2 text-xs text-slate-300 hover:bg-white/5 hover:text-white"
                >
                  <span className="material-symbols-outlined text-base">
                    person
                  </span>
                  <span>Hồ sơ cá nhân</span>
                </button>
                <button
                  type="button"
                  onClick={handleLogout}
                  disabled={isLoggingOut}
                  className="flex w-full items-center gap-3 px-4 py-2 text-xs text-red-400 hover:bg-red-500/10"
                >
                  <span className="material-symbols-outlined text-base">
                    logout
                  </span>
                  <span>{isLoggingOut ? "Đang đăng xuất..." : "Đăng xuất"}</span>
                </button>
              </div>
            </div>
          )}
        </div>
      </div>
    </header>
  );
};
