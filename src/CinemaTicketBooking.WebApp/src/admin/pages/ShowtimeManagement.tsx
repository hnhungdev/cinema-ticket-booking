import React, { useState, useMemo } from "react";
import { AdminLayout } from "../components/AdminLayout";
import { CreateShowtimeModal } from "../components/CreateShowtimeModal";
import { ShowtimeDetailModal } from "../components/ShowtimeDetailModal";
import { ShowtimeSeatMapModal } from "../components/ShowtimeSeatMapModal";
import type {
  CreateShowTimeDto,
  ShowTimeCalendarModel,
} from "../types/ShowTime";
import { useToast } from "../../shared/contexts/ToastContext";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import {
  useShowtimeCalendar,
  useShowtimeMasterData,
  useCreateShowtimeMutation,
  useDeleteShowtimeMutation,
} from "../hooks/useShowtimes";

export const ShowtimeManagement: React.FC = () => {
  const { success, error: toastError } = useToast();

  // Date State: YYYY-MM-DD
  const [selectedDate, setSelectedDate] = useState<string>(() => {
    const today = new Date();
    const y = today.getFullYear();
    const m = String(today.getMonth() + 1).padStart(2, "0");
    const d = String(today.getDate()).padStart(2, "0");
    return `${y}-${m}-${d}`;
  });

  const [selectedCinemaId, setSelectedCinemaId] = useState<string>("");
  const [searchMovie, setSearchMovie] = useState<string>("");

  // TanStack Query
  const { data: calendarData, isLoading } = useShowtimeCalendar(selectedDate);
  const showtimes = useMemo(() => calendarData ?? [], [calendarData]);

  const { data: masterDataRes } = useShowtimeMasterData();
  const masterData = masterDataRes ?? { movies: [], cinemas: [] };

  const createMutation = useCreateShowtimeMutation();
  const deleteMutation = useDeleteShowtimeMutation();

  // Modals state
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [detailShowtime, setDetailShowtime] =
    useState<ShowTimeCalendarModel | null>(null);
  const [isDetailOpen, setIsDetailOpen] = useState(false);
  const [seatMapShowtime, setSeatMapShowtime] =
    useState<ShowTimeCalendarModel | null>(null);
  const [isSeatMapOpen, setIsSeatMapOpen] = useState(false);

  // Date Quick Selector Buttons (7 days)
  const dateButtons = useMemo(() => {
    const list = [];
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const daysOfWeek = ["CN", "T2", "T3", "T4", "T5", "T6", "T7"];

    for (let i = 0; i < 7; i++) {
      const d = new Date(today);
      d.setDate(today.getDate() + i);

      const y = d.getFullYear();
      const m = String(d.getMonth() + 1).padStart(2, "0");
      const day = String(d.getDate()).padStart(2, "0");
      const dateStr = `${y}-${m}-${day}`;

      list.push({
        dateStr,
        dayName: i === 0 ? "Hôm nay" : daysOfWeek[d.getDay()],
        dayNum: `${day}/${m}`,
        isSelected: dateStr === selectedDate,
      });
    }
    return list;
  }, [selectedDate]);

  const changeDateByDelta = (delta: number) => {
    const parts = selectedDate.split("-");
    const d = new Date(
      Number(parts[0]),
      Number(parts[1]) - 1,
      Number(parts[2]),
    );
    d.setDate(d.getDate() + delta);

    const y = d.getFullYear();
    const m = String(d.getMonth() + 1).padStart(2, "0");
    const day = String(d.getDate()).padStart(2, "0");
    setSelectedDate(`${y}-${m}-${day}`);
  };

  const resetToToday = () => {
    const today = new Date();
    const y = today.getFullYear();
    const m = String(today.getMonth() + 1).padStart(2, "0");
    const day = String(today.getDate()).padStart(2, "0");
    setSelectedDate(`${y}-${m}-${day}`);
    setSelectedCinemaId("");
    setSearchMovie("");
  };

  // Group showtimes by Cinema -> Screen (for Cards View)
  const groupedCinemas = useMemo(() => {
    let filtered = showtimes;
    if (selectedCinemaId) {
      filtered = filtered.filter((s) => s.cinemaId === selectedCinemaId);
    }
    if (searchMovie.trim()) {
      filtered = filtered.filter(
        (s) =>
          s.movieName.toLowerCase().includes(searchMovie.toLowerCase()) ||
          s.screenCode.toLowerCase().includes(searchMovie.toLowerCase()),
      );
    }

    const map: Record<
      string,
      {
        id: string;
        name: string;
        screens: Record<
          string,
          {
            id: string;
            code: string;
            showtimes: ShowTimeCalendarModel[];
          }
        >;
      }
    > = {};

    filtered.forEach((st) => {
      if (!map[st.cinemaId]) {
        map[st.cinemaId] = {
          id: st.cinemaId,
          name: st.cinemaName,
          screens: {},
        };
      }

      if (!map[st.cinemaId].screens[st.screenId]) {
        map[st.cinemaId].screens[st.screenId] = {
          id: st.screenId,
          code: st.screenCode,
          showtimes: [],
        };
      }

      map[st.cinemaId].screens[st.screenId].showtimes.push(st);
    });

    return Object.values(map).map((c) => ({
      ...c,
      screensList: Object.values(c.screens).sort((a, b) =>
        a.code.localeCompare(b.code),
      ),
    }));
  }, [showtimes, selectedCinemaId, searchMovie]);

  // Extract Cinemas list for dropdown filter
  const cinemasFilterOptions = useMemo(() => {
    const map = new Map<string, string>();
    showtimes.forEach((st) => {
      if (!map.has(st.cinemaId)) {
        map.set(st.cinemaId, st.cinemaName);
      }
    });
    return Array.from(map.entries()).map(([id, name]) => ({ id, name }));
  }, [showtimes]);

  // Format helper
  const formatTimeRange = (startAtStr: string, endAtStr: string) => {
    const startAt = new Date(startAtStr);
    const endAt = endAtStr
      ? new Date(endAtStr)
      : new Date(startAt.getTime() + 120 * 60000);

    const formatTime = (d: Date) =>
      `${String(d.getHours()).padStart(2, "0")}:${String(
        d.getMinutes(),
      ).padStart(2, "0")}`;

    return `${formatTime(startAt)} — ${formatTime(endAt)}`;
  };

  const getScreenTypeBadge = (type: number) => {
    switch (type) {
      case 2:
        return (
          <span className="rounded-md border border-secondary/40 bg-secondary/15 px-2 py-0.5 text-[10px] font-bold text-secondary shadow-[0_0_8px_rgba(0,244,254,0.15)] font-mono">
            IMAX
          </span>
        );
      case 1:
        return (
          <span className="rounded-md border border-purple-500/30 bg-purple-500/15 px-2 py-0.5 text-[10px] font-bold text-purple-300 font-mono">
            3D
          </span>
        );
      case 0:
      default:
        return (
          <span className="rounded-md border border-white/10 bg-white/5 px-2 py-0.5 text-[10px] font-bold text-slate-300 font-mono">
            2D
          </span>
        );
    }
  };

  const getShowtimeStatusBadge = (startAtStr: string, endAtStr: string) => {
    const now = new Date();
    const startAt = new Date(startAtStr);
    const endAt = endAtStr
      ? new Date(endAtStr)
      : new Date(startAt.getTime() + 120 * 60000);

    if (now > endAt) {
      return (
        <span className="inline-flex items-center gap-1.5 rounded-full border border-slate-500/20 bg-slate-500/10 px-2.5 py-0.5 text-[10px] font-bold text-slate-400">
          <span className="h-1.5 w-1.5 rounded-full bg-slate-500" />
          Đã chiếu
        </span>
      );
    }

    if (now >= startAt && now <= endAt) {
      return (
        <span className="inline-flex items-center gap-1.5 rounded-full border border-emerald-500/20 bg-emerald-500/10 px-2.5 py-0.5 text-[10px] font-bold text-emerald-400">
          <span className="h-1.5 w-1.5 rounded-full bg-emerald-400 animate-pulse" />
          Đang chiếu
        </span>
      );
    }

    return (
      <span className="inline-flex items-center gap-1.5 rounded-full border border-primary/20 bg-primary/10 px-2.5 py-0.5 text-[10px] font-bold text-primary">
        <span className="h-1.5 w-1.5 rounded-full bg-primary" />
        Sắp chiếu
      </span>
    );
  };

  // Handlers
  const handleCreateSubmit = async (formData: CreateShowTimeDto) => {
    try {
      await createMutation.mutateAsync(formData);
      success("Tạo suất chiếu thành công!");
      setIsCreateOpen(false);
    } catch (error) {
      toastError(
        getApiErrorMessage(
          error,
          "Không thể tạo suất chiếu (có thể bị trùng giờ chiếu).",
        ),
      );
    }
  };

  const handleCancelShowtime = async (id: string) => {
    try {
      await deleteMutation.mutateAsync(id);
      success("Đã hủy suất chiếu thành công!");
    } catch (error) {
      toastError(getApiErrorMessage(error, "Không thể hủy suất chiếu này."));
    }
  };

  return (
    <AdminLayout
      title="Quản lý Lịch Chiếu"
      subtitle="Theo dõi, sắp xếp lịch chiếu phim phân nhóm theo cụm rạp và phòng chiếu"
    >
      <div className="space-y-6">
        {/* Date Filter & Cinema Bar */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-4 shadow-2xl space-y-4">
          {/* Top Row: Quick Date Selection + Create */}
          <div className="flex flex-col xl:flex-row xl:items-center gap-3">
            {/* Quick Day Selection */}
            <div className="flex-1 min-w-0 flex items-center gap-2 overflow-x-auto pb-1 scrollbar-thin scrollbar-thumb-white/10">
              {dateButtons.map((btn) => (
                <button
                  key={btn.dateStr}
                  type="button"
                  onClick={() => setSelectedDate(btn.dateStr)}
                  className={`flex flex-col items-center justify-center min-w-[76px] px-3 py-2 rounded-xl border transition-all flex-shrink-0 ${
                    btn.isSelected
                      ? "bg-secondary/15 border-secondary text-secondary shadow-[0_0_12px_rgba(0,244,254,0.25)] font-bold"
                      : "bg-surface-container border-white/5 text-slate-400 hover:bg-white/5 hover:text-slate-200"
                  }`}
                >
                  <span className="text-[10px] uppercase tracking-wider mb-0.5">
                    {btn.dayName}
                  </span>

                  <span className="text-xs font-headline font-semibold">
                    {btn.dayNum}
                  </span>
                </button>
              ))}
            </div>

            {/* Create Showtime */}
            <button
              type="button"
              onClick={() => setIsCreateOpen(true)}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary to-secondary px-6 py-2.5 text-xs font-bold text-[#002f3b] shadow-lg shadow-secondary/25 hover:brightness-110 active:scale-95 transition-all whitespace-nowrap shrink-0"
            >
              <span className="material-symbols-outlined text-lg">add</span>
              <span>Tạo Suất Chiếu</span>
            </button>
          </div>

          {/* Divider */}
          <div className="border-t border-white/5" />

          {/* Bottom Row: Filters + Date Navigation */}
          <div className="flex flex-col xl:flex-row xl:items-center gap-3">
            {/* Left: Cinema Filter + Search */}
            <div className="flex flex-1 flex-col sm:flex-row items-center gap-3 min-w-0">
              {/* Cinema Filter */}
              <select
                value={selectedCinemaId}
                onChange={(e) => setSelectedCinemaId(e.target.value)}
                className="w-full sm:w-56 h-10 px-3.5 rounded-xl bg-surface-container border border-white/10 text-xs text-on-surface focus:border-secondary focus:outline-none focus:ring-1 focus:ring-secondary cursor-pointer"
              >
                <option value="" className="bg-[#1c2028]">
                  -- Tất cả cụm rạp --
                </option>

                {cinemasFilterOptions.map((c) => (
                  <option key={c.id} value={c.id} className="bg-[#1c2028]">
                    {c.name}
                  </option>
                ))}
              </select>

              {/* Search Movie / Room */}
              <div className="relative w-full sm:flex-1 sm:max-w-md">
                <span className="material-symbols-outlined absolute left-3 top-1/2 -translate-y-1/2 text-lg text-slate-500">
                  search
                </span>

                <input
                  type="text"
                  value={searchMovie}
                  onChange={(e) => setSearchMovie(e.target.value)}
                  placeholder="Tìm phim, phòng chiếu..."
                  className="w-full h-10 pl-9 pr-3 rounded-xl bg-surface-container border border-white/10 text-xs text-on-surface placeholder:text-slate-500 focus:border-secondary focus:outline-none focus:ring-1 focus:ring-secondary"
                />
              </div>
            </div>

            {/* Right: Date Navigation */}
            <div className="flex items-center gap-2 shrink-0">
              <button
                type="button"
                onClick={() => changeDateByDelta(-1)}
                title="Lùi 1 ngày"
                className="h-10 w-10 flex items-center justify-center rounded-xl border border-white/5 bg-surface-container text-slate-300 hover:bg-white/10 transition-colors"
              >
                <span className="material-symbols-outlined text-base">
                  chevron_left
                </span>
              </button>

              <input
                type="date"
                value={selectedDate}
                onChange={(e) => setSelectedDate(e.target.value)}
                className="h-10 px-3.5 rounded-xl bg-surface-container border border-white/10 text-xs font-bold text-on-surface focus:border-secondary focus:outline-none text-center font-mono w-36"
              />

              <button
                type="button"
                onClick={() => changeDateByDelta(1)}
                title="Tiến 1 ngày"
                className="h-10 w-10 flex items-center justify-center rounded-xl border border-white/5 bg-surface-container text-slate-300 hover:bg-white/10 transition-colors"
              >
                <span className="material-symbols-outlined text-base">
                  chevron_right
                </span>
              </button>

              <div className="w-px h-6 bg-white/10 mx-1 hidden sm:block" />

              <button
                type="button"
                onClick={resetToToday}
                title="Về ngày hôm nay"
                className="h-10 w-10 flex items-center justify-center rounded-xl border border-secondary/30 bg-secondary/10 text-secondary hover:bg-secondary/20 transition-all"
              >
                <span className="material-symbols-outlined text-base">
                  refresh
                </span>
              </button>
            </div>
          </div>
        </div>

        {/* Grouped Cards View (Áp dụng thống nhất cho cả Desktop, Tablet & Mobile) */}
        <div className="space-y-6">
          {isLoading ? (
            <div className="p-16 text-center text-slate-400 flex flex-col items-center justify-center gap-2 rounded-2xl border border-white/5 bg-[#161a21]">
              <span className="material-symbols-outlined animate-spin text-2xl text-secondary">
                progress_activity
              </span>
              <span className="text-xs">Đang tải danh sách suất chiếu...</span>
            </div>
          ) : groupedCinemas.length === 0 ? (
            <div className="p-16 text-center text-slate-400 rounded-2xl border border-white/5 bg-[#161a21] flex flex-col items-center justify-center gap-2">
              <span className="material-symbols-outlined text-4xl text-slate-600">
                calendar_today
              </span>
              <p className="font-semibold text-slate-300">
                Không có suất chiếu nào trong ngày {selectedDate}
              </p>
              <p className="text-[11px] text-slate-500">
                Nhấn "Tạo Suất Chiếu" để bắt đầu lên lịch mới.
              </p>
            </div>
          ) : (
            groupedCinemas.map((cinema) => (
              <div
                key={cinema.id}
                className="rounded-2xl border border-white/5 bg-[#161a21] p-5 lg:p-6 shadow-2xl space-y-6"
              >
                {/* Cinema Group Header */}
                <div className="flex items-center justify-between border-b border-white/5 pb-4">
                  <h3 className="font-headline font-bold text-lg text-on-surface flex items-center gap-3">
                    <span className="w-3 h-3 rounded-full bg-secondary shadow-[0_0_10px_#00f4fe]" />
                    <span>{cinema.name}</span>
                  </h3>
                  <span className="text-xs text-on-surface-variant font-mono">
                    {cinema.screensList.reduce(
                      (acc, scr) => acc + scr.showtimes.length,
                      0,
                    )}{" "}
                    suất chiếu
                  </span>
                </div>

                {/* Screens & Showtimes Cards */}
                <div className="space-y-5">
                  {cinema.screensList.map((screen) => (
                    <div
                      key={screen.id}
                      className="rounded-xl border border-white/5 bg-white/[0.01] p-4 space-y-3"
                    >
                      {/* Screen Title */}
                      <div className="flex items-center justify-between">
                        <div className="flex items-center gap-2">
                          <span className="material-symbols-outlined text-secondary text-base">
                            sensors
                          </span>
                          <span className="font-headline font-bold text-sm text-secondary">
                            {screen.code}
                          </span>
                        </div>
                        <span className="text-[11px] text-slate-400">
                          {screen.showtimes.length} suất
                        </span>
                      </div>

                      {/* Showtime Cards Grid */}
                      <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 xl:grid-cols-4 gap-3.5">
                        {screen.showtimes.map((st) => {
                          const timeRange = formatTimeRange(
                            st.startAt,
                            st.endAt,
                          );
                          const isFuture = new Date(st.startAt) > new Date();

                          return (
                            <div
                              key={st.showtimeId}
                              className="group relative rounded-2xl border border-white/10 bg-surface-container p-4 hover:border-secondary/50 hover:bg-white/[0.04] transition-all duration-300 shadow-md flex flex-col justify-between space-y-3"
                            >
                              {/* Card Header: Movie & Format */}
                              <div className="flex items-start justify-between gap-2">
                                <div className="space-y-0.5 flex-1 min-w-0">
                                  <p
                                    onClick={() => {
                                      setDetailShowtime(st);
                                      setIsDetailOpen(true);
                                    }}
                                    className="font-headline font-bold text-sm text-on-surface truncate cursor-pointer group-hover:text-secondary transition-colors"
                                    title={st.movieName}
                                  >
                                    {st.movieName}
                                  </p>
                                  <p className="text-[10px] text-slate-500 font-mono">
                                    ID: {st.showtimeId}
                                  </p>
                                </div>
                                {getScreenTypeBadge(st.screenType)}
                              </div>

                              {/* Card Body: Time Range & Status */}
                              <div className="space-y-2 pt-1 border-t border-white/5">
                                <div className="flex items-center justify-between">
                                  <span className="text-[11px] text-slate-400 font-medium">
                                    Giờ chiếu:
                                  </span>
                                  <span className="font-mono font-bold text-sm text-slate-200">
                                    {timeRange}
                                  </span>
                                </div>

                                <div className="flex items-center justify-between">
                                  <span className="text-[11px] text-slate-400 font-medium">
                                    Tình trạng:
                                  </span>
                                  {getShowtimeStatusBadge(st.startAt, st.endAt)}
                                </div>
                              </div>

                              {/* Card Actions Footer */}
                              <div className="flex items-center justify-end gap-2 pt-2 border-t border-white/5">
                                {/* Xem ghế */}
                                <button
                                  type="button"
                                  onClick={() => {
                                    setSeatMapShowtime(st);
                                    setIsSeatMapOpen(true);
                                  }}
                                  title="Xem tình trạng ghế"
                                  className="flex h-8 items-center gap-1.5 px-3 rounded-lg border border-white/5 bg-white/5 text-slate-300 hover:border-secondary/50 hover:bg-secondary/10 hover:text-secondary text-[11px] font-semibold transition-all"
                                >
                                  <span className="material-symbols-outlined text-sm">
                                    event_seat
                                  </span>
                                  <span>Xem ghế</span>
                                </button>

                                {/* Chi tiết */}
                                <button
                                  type="button"
                                  onClick={() => {
                                    setDetailShowtime(st);
                                    setIsDetailOpen(true);
                                  }}
                                  title="Chi tiết suất chiếu"
                                  className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/5 bg-white/5 text-slate-400 hover:border-primary/50 hover:bg-primary/10 hover:text-primary transition-all"
                                >
                                  <span className="material-symbols-outlined text-base">
                                    info
                                  </span>
                                </button>

                                {/* Hủy suất chiếu */}
                                {isFuture && (
                                  <button
                                    type="button"
                                    onClick={() =>
                                      handleCancelShowtime(st.showtimeId)
                                    }
                                    disabled={
                                      deleteMutation.isPending &&
                                      deleteMutation.variables === st.showtimeId
                                    }
                                    title="Hủy suất chiếu"
                                    className="flex h-8 w-8 items-center justify-center rounded-lg border border-white/5 bg-white/5 text-red-400 hover:border-red-500/50 hover:bg-red-500/10 hover:text-red-300 transition-all"
                                  >
                                    {deleteMutation.isPending &&
                                    deleteMutation.variables ===
                                      st.showtimeId ? (
                                      <span className="material-symbols-outlined animate-spin text-sm">
                                        progress_activity
                                      </span>
                                    ) : (
                                      <span className="material-symbols-outlined text-base">
                                        delete
                                      </span>
                                    )}
                                  </button>
                                )}
                              </div>
                            </div>
                          );
                        })}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            ))
          )}
        </div>
      </div>

      {/* Create Showtime Modal */}
      <CreateShowtimeModal
        isOpen={isCreateOpen}
        onClose={() => setIsCreateOpen(false)}
        onSubmit={handleCreateSubmit}
        masterData={masterData}
        defaultDate={selectedDate}
      />

      {/* Showtime Details Modal */}
      <ShowtimeDetailModal
        isOpen={isDetailOpen}
        onClose={() => setIsDetailOpen(false)}
        showtime={detailShowtime}
        onViewSeats={(st) => {
          setSeatMapShowtime(st);
          setIsSeatMapOpen(true);
        }}
        onCancelShowtime={handleCancelShowtime}
      />

      {/* Showtime Seat Status Map Modal */}
      <ShowtimeSeatMapModal
        isOpen={isSeatMapOpen}
        onClose={() => setIsSeatMapOpen(false)}
        showtime={seatMapShowtime}
      />
    </AdminLayout>
  );
};

export default ShowtimeManagement;
