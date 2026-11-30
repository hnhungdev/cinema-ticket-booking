import React, { useState } from "react";
import { Link } from "react-router-dom";
import { AdminLayout } from "../components/AdminLayout";
import { RevenueChart } from "../components/RevenueChart";
import { useDashboard } from "../hooks/useDashboard";

export const DashboardManagement: React.FC = () => {
  const { data, isLoading } = useDashboard();

  // Chart Controls
  const [chartPeriod, setChartPeriod] = useState<"weekly" | "monthly" | "yearly">(
    "monthly",
  );
  const [chartType, setChartType] = useState<"bar" | "line">("bar");

  const summary = data?.summary;
  const activeChartData =
    chartPeriod === "weekly"
      ? data?.weeklyRevenueChart
      : chartPeriod === "yearly"
        ? data?.yearlyRevenueChart
        : data?.monthlyRevenueChart;

  return (
    <AdminLayout
      title="Tổng Quan Hệ Thống"
      subtitle="Theo dõi hiệu suất doanh thu, số lượng vé và hoạt động của các cụm rạp trên toàn hệ thống"
    >
      <div className="space-y-6">
        {/* Row 1: KPI Statistics Cards */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          {/* Today Revenue */}
          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between relative overflow-hidden group">
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                <p className="text-[11px] font-bold tracking-wider uppercase text-on-surface-variant">
                  Doanh thu hôm nay
                </p>
                {summary && (
                  <span
                    className={`inline-flex items-center gap-0.5 text-[11px] font-bold ${
                      summary.revenueTrend >= 0 ? "text-emerald-400" : "text-red-400"
                    }`}
                  >
                    <span className="material-symbols-outlined text-xs">
                      {summary.revenueTrend >= 0 ? "trending_up" : "trending_down"}
                    </span>
                    {summary.revenueTrend >= 0 ? "+" : ""}
                    {summary.revenueTrend}%
                  </span>
                )}
              </div>
              <p className="text-2xl font-black text-on-surface font-headline">
                {isLoading ? "..." : (summary?.todayRevenue ?? 0).toLocaleString()}₫
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-primary/10 text-primary">
              <span className="material-symbols-outlined text-2xl">payments</span>
            </div>
          </div>

          {/* Today Tickets */}
          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between relative overflow-hidden group">
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                <p className="text-[11px] font-bold tracking-wider uppercase text-on-surface-variant">
                  Vé đã bán hôm nay
                </p>
                {summary && (
                  <span
                    className={`inline-flex items-center gap-0.5 text-[11px] font-bold ${
                      summary.ticketTrend >= 0 ? "text-emerald-400" : "text-red-400"
                    }`}
                  >
                    <span className="material-symbols-outlined text-xs">
                      {summary.ticketTrend >= 0 ? "trending_up" : "trending_down"}
                    </span>
                    {summary.ticketTrend >= 0 ? "+" : ""}
                    {summary.ticketTrend}%
                  </span>
                )}
              </div>
              <p className="text-2xl font-black text-secondary font-headline">
                {isLoading ? "..." : (summary?.todayTickets ?? 0).toLocaleString()}
                <span className="text-xs text-slate-400 ml-1 font-sans font-normal">vé</span>
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-secondary/10 text-secondary">
              <span className="material-symbols-outlined text-2xl">local_activity</span>
            </div>
          </div>

          {/* Concession Revenue */}
          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between relative overflow-hidden group">
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                <p className="text-[11px] font-bold tracking-wider uppercase text-on-surface-variant">
                  Doanh thu bắp nước
                </p>
                {summary && (
                  <span
                    className={`inline-flex items-center gap-0.5 text-[11px] font-bold ${
                      summary.concessionTrend >= 0 ? "text-emerald-400" : "text-red-400"
                    }`}
                  >
                    <span className="material-symbols-outlined text-xs">
                      {summary.concessionTrend >= 0 ? "trending_up" : "trending_down"}
                    </span>
                    {summary.concessionTrend >= 0 ? "+" : ""}
                    {summary.concessionTrend}%
                  </span>
                )}
              </div>
              <p className="text-2xl font-black text-amber-300 font-headline">
                {isLoading ? "..." : (summary?.todayConcessionRevenue ?? 0).toLocaleString()}₫
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-amber-500/10 text-amber-400">
              <span className="material-symbols-outlined text-2xl">lunch_dining</span>
            </div>
          </div>

          {/* Now Showing Movies */}
          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-5 shadow-xl flex items-center justify-between relative overflow-hidden group">
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                <p className="text-[11px] font-bold tracking-wider uppercase text-on-surface-variant">
                  Phim đang chiếu
                </p>
                <span className="inline-flex items-center gap-1 rounded-full bg-emerald-500/10 px-2 py-0.5 text-[9px] font-bold text-emerald-400 border border-emerald-500/20">
                  <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 animate-pulse"></span>
                  LIVE
                </span>
              </div>
              <p className="text-2xl font-black text-on-surface font-headline">
                {isLoading ? "..." : (summary?.totalNowShowingMovies ?? 0)}
                <span className="text-xs text-slate-400 ml-1 font-sans font-normal">phim</span>
              </p>
            </div>
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-primary/10 text-primary">
              <span className="material-symbols-outlined text-2xl">theaters</span>
            </div>
          </div>
        </div>

        {/* Row 2: Charts and Cluster Distribution */}
        <div className="grid grid-cols-1 xl:grid-cols-3 gap-6">
          {/* Revenue Analytics (2 Columns on XL) */}
          <div className="xl:col-span-2 rounded-2xl border border-white/5 bg-[#161a21] p-6 shadow-2xl space-y-6">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-white/5 pb-4">
              <div>
                <h4 className="font-headline font-bold text-lg text-on-surface flex items-center gap-2.5">
                  <span className="w-2.5 h-2.5 rounded-full bg-secondary shadow-[0_0_8px_#00f4fe]"></span>
                  Phân Tích Doanh Thu
                </h4>
                <p className="text-xs text-on-surface-variant mt-0.5">
                  Biểu đồ hiệu suất doanh thu phòng vé theo dòng thời gian
                </p>
              </div>

              {/* Chart Controls */}
              <div className="flex flex-wrap items-center gap-2.5">
                {/* Period Selector */}
                <div className="flex items-center rounded-xl bg-surface-container border border-white/5 p-1 h-9">
                  <button
                    type="button"
                    onClick={() => setChartPeriod("weekly")}
                    className={`px-3 py-1 text-[11px] font-bold rounded-lg transition-all ${
                      chartPeriod === "weekly"
                        ? "bg-secondary text-[#0a101d] shadow-[0_0_10px_rgba(0,244,254,0.3)]"
                        : "text-slate-400 hover:text-white"
                    }`}
                  >
                    Tuần
                  </button>
                  <button
                    type="button"
                    onClick={() => setChartPeriod("monthly")}
                    className={`px-3 py-1 text-[11px] font-bold rounded-lg transition-all ${
                      chartPeriod === "monthly"
                        ? "bg-secondary text-[#0a101d] shadow-[0_0_10px_rgba(0,244,254,0.3)]"
                        : "text-slate-400 hover:text-white"
                    }`}
                  >
                    Tháng
                  </button>
                  <button
                    type="button"
                    onClick={() => setChartPeriod("yearly")}
                    className={`px-3 py-1 text-[11px] font-bold rounded-lg transition-all ${
                      chartPeriod === "yearly"
                        ? "bg-secondary text-[#0a101d] shadow-[0_0_10px_rgba(0,244,254,0.3)]"
                        : "text-slate-400 hover:text-white"
                    }`}
                  >
                    Năm
                  </button>
                </div>

                {/* Type Selector (Bar / Line) */}
                <div className="flex items-center rounded-xl bg-surface-container border border-white/5 p-1 h-9">
                  <button
                    type="button"
                    onClick={() => setChartType("bar")}
                    className={`flex h-7 w-7 items-center justify-center rounded-lg transition-all ${
                      chartType === "bar"
                        ? "bg-primary/20 text-primary border border-primary/40"
                        : "text-slate-400 hover:text-white"
                    }`}
                    title="Biểu đồ cột"
                  >
                    <span className="material-symbols-outlined text-base">bar_chart</span>
                  </button>
                  <button
                    type="button"
                    onClick={() => setChartType("line")}
                    className={`flex h-7 w-7 items-center justify-center rounded-lg transition-all ${
                      chartType === "line"
                        ? "bg-secondary/20 text-secondary border border-secondary/40"
                        : "text-slate-400 hover:text-white"
                    }`}
                    title="Biểu đồ đường"
                  >
                    <span className="material-symbols-outlined text-base">show_chart</span>
                  </button>
                </div>
              </div>
            </div>

            {/* Chart Container */}
            {isLoading || !activeChartData ? (
              <div className="h-[260px] flex items-center justify-center text-slate-400 text-xs">
                <span className="material-symbols-outlined animate-spin text-2xl text-primary mr-2">
                  progress_activity
                </span>
                Đang vẽ biểu đồ...
              </div>
            ) : (
              <RevenueChart chartData={activeChartData} chartType={chartType} />
            )}
          </div>

          {/* Cluster Revenue Share */}
          <div className="rounded-2xl border border-white/5 bg-[#161a21] p-6 shadow-2xl flex flex-col justify-between">
            <div>
              <div className="flex items-center justify-between border-b border-white/5 pb-4 mb-5">
                <h4 className="font-headline font-bold text-lg text-on-surface flex items-center gap-2">
                  <span className="material-symbols-outlined text-primary text-xl">hub</span>
                  Doanh Thu Cụm Rạp
                </h4>
                <span className="text-[10px] font-bold text-slate-400 uppercase tracking-wider bg-surface-container px-2.5 py-1 rounded-lg border border-white/5">
                  Tháng này
                </span>
              </div>

              {/* Cluster items */}
              <div className="space-y-4">
                {isLoading ? (
                  <div className="py-8 text-center text-xs text-slate-400">
                    <span className="material-symbols-outlined animate-spin text-2xl text-primary mb-2">
                      progress_activity
                    </span>
                    <p>Đang tải dữ liệu rạp...</p>
                  </div>
                ) : !data?.cinemaRevenues || data.cinemaRevenues.length === 0 ? (
                  <div className="py-8 text-center text-xs text-slate-400">
                    Chưa có số liệu cụm rạp.
                  </div>
                ) : (
                  data.cinemaRevenues.map((cinema, idx) => (
                    <div key={idx} className="group">
                      <div className="flex items-center justify-between text-xs mb-1.5">
                        <span className="font-semibold text-slate-200 group-hover:text-primary transition-colors truncate max-w-[170px]">
                          {cinema.cinemaName}
                        </span>
                        <div className="flex items-center gap-1.5">
                          <span className="font-bold text-secondary font-mono">
                            {cinema.revenue.toLocaleString()}₫
                          </span>
                          <span className="text-[10px] text-slate-400 font-mono">
                            ({cinema.percentage}%)
                          </span>
                        </div>
                      </div>
                      <div className="w-full bg-surface-container rounded-full h-2 overflow-hidden border border-white/5">
                        <div
                          className="bg-gradient-to-r from-primary to-secondary h-full rounded-full transition-all duration-700 ease-out"
                          style={{ width: `${cinema.percentage}%` }}
                        ></div>
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>

            <Link
              to="/admin/cinemas"
              className="mt-6 flex items-center justify-center gap-2 w-full py-2.5 rounded-xl border border-white/10 bg-surface-container hover:bg-white/5 text-xs font-bold text-slate-300 hover:text-white transition-all uppercase tracking-wider"
            >
              <span>Xem Quản Lý Cụm Rạp</span>
              <span className="material-symbols-outlined text-sm">arrow_forward</span>
            </Link>
          </div>
        </div>

        {/* Row 3: Top Performing Movies Table */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] shadow-2xl overflow-hidden">
          <div className="flex items-center justify-between border-b border-white/5 px-6 py-5">
            <div>
              <h4 className="font-headline font-bold text-lg text-on-surface flex items-center gap-2.5">
                <span className="w-2.5 h-2.5 rounded-full bg-primary shadow-[0_0_8px_#61b4fe]"></span>
                Top Phim Doanh Thu Hàng Đầu
              </h4>
              <p className="text-xs text-on-surface-variant mt-0.5">
                Bảng xếp hạng phim có doanh thu và số lượng vé bán ra cao nhất
              </p>
            </div>

            <Link
              to="/admin/movies"
              className="inline-flex items-center gap-1.5 text-xs font-bold text-secondary hover:underline"
            >
              <span>Xem Tất Cả Phim</span>
              <span className="material-symbols-outlined text-sm">arrow_forward</span>
            </Link>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse min-w-[750px]">
              <thead className="border-b border-white/5 bg-white/[0.02]">
                <tr>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Phim
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant">
                    Ngày khởi chiếu
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-right">
                    Doanh thu
                  </th>
                  <th className="px-6 py-4 text-[10px] font-bold uppercase tracking-[0.2em] text-on-surface-variant text-right">
                    Số vé đã bán
                  </th>
                </tr>
              </thead>

              <tbody className="divide-y divide-white/5 text-xs">
                {isLoading ? (
                  <tr>
                    <td colSpan={4} className="px-6 py-12 text-center text-slate-400">
                      <div className="flex flex-col items-center justify-center gap-2">
                        <span className="material-symbols-outlined animate-spin text-2xl text-primary">
                          progress_activity
                        </span>
                        <span>Đang tải danh sách phim...</span>
                      </div>
                    </td>
                  </tr>
                ) : !data?.topMovies || data.topMovies.length === 0 ? (
                  <tr>
                    <td colSpan={4} className="px-6 py-12 text-center text-slate-400">
                      Chưa có số liệu phim.
                    </td>
                  </tr>
                ) : (
                  data.topMovies.map((movie) => (
                    <tr
                      key={movie.movieId}
                      className="group transition-colors hover:bg-white/[0.02]"
                    >
                      {/* Movie title & Thumbnail */}
                      <td className="px-6 py-4">
                        <div className="flex items-center gap-4">
                          <div className="h-14 w-10 flex-shrink-0 overflow-hidden rounded-lg bg-surface-container border border-white/5 shadow-sm">
                            <img
                              src={movie.thumbnailUrl}
                              alt={movie.title}
                              className="h-full w-full object-cover group-hover:scale-105 transition-transform duration-300"
                              loading="lazy"
                            />
                          </div>
                          <div>
                            <p className="font-headline font-bold text-on-surface group-hover:text-primary transition-colors text-sm">
                              {movie.title}
                            </p>
                            <p className="text-[11px] text-slate-400">{movie.genre}</p>
                          </div>
                        </div>
                      </td>

                      {/* Release date */}
                      <td className="px-6 py-4 text-on-surface-variant font-mono">
                        {new Date(movie.releaseDate).toLocaleDateString("vi-VN", {
                          day: "2-digit",
                          month: "2-digit",
                          year: "numeric",
                        })}
                      </td>

                      {/* Revenue */}
                      <td className="px-6 py-4 text-right font-mono font-bold text-sm text-secondary">
                        {movie.revenue.toLocaleString()}₫
                      </td>

                      {/* Tickets sold */}
                      <td className="px-6 py-4 text-right">
                        <span className="inline-flex items-center gap-1 font-mono font-bold text-slate-200 bg-surface-container px-2.5 py-1 rounded-lg border border-white/5">
                          {movie.ticketsSold.toLocaleString()}
                          <span className="text-[10px] text-slate-400 font-sans font-normal">
                            vé
                          </span>
                        </span>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </AdminLayout>
  );
};

export default DashboardManagement;
