import React from "react";

export const AdminFooter: React.FC = () => {
  return (
    <footer className="w-full border-t border-white/5 bg-[#0b0e14] px-6 py-4">
      <div className="flex flex-col items-center justify-between gap-2 sm:flex-row text-[11px] text-on-surface-variant">
        <div>
          <span>© 2026 </span>
          <strong className="text-slate-300">Vicinema Management System</strong>
          <span>. All rights reserved.</span>
        </div>
        <div className="flex items-center gap-4">
          <span className="text-[10px] tracking-wider uppercase bg-white/5 px-2 py-0.5 rounded border border-white/10 text-secondary">
            v2.0.0 React SPA
          </span>
          <a
            href="https://github.com/hnhungdev/CinemaTicketBooking"
            target="_blank"
            rel="noreferrer"
            className="hover:text-primary transition-colors"
          >
            Tài liệu & Hỗ trợ
          </a>
        </div>
      </div>
    </footer>
  );
};
