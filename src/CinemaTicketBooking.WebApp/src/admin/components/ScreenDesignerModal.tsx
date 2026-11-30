import React, { useState, useEffect, useMemo } from "react";
import {
  SeatMapCell,
  type CreateScreenDto,
  type ScreenDto,
  type ScreenType,
  type UpdateScreenDto,
} from "../types/Screen";
import type { CinemaDto } from "../types/Cinema";
import { useToast } from "../../shared/contexts/ToastContext";

interface ScreenDesignerModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSubmit: (data: CreateScreenDto | UpdateScreenDto) => Promise<void>;
  initialData?: ScreenDto | null;
  cinemas: CinemaDto[];
  defaultCinemaId?: string;
}

export const ScreenDesignerModal: React.FC<ScreenDesignerModalProps> = ({
  isOpen,
  onClose,
  onSubmit,
  initialData,
  cinemas,
  defaultCinemaId,
}) => {
  const { error: toastError, warning } = useToast();
  const isEdit = Boolean(initialData);

  // Form State
  const [cinemaId, setCinemaId] = useState(defaultCinemaId || "");
  const [code, setCode] = useState("");
  const [screenType, setScreenType] = useState<ScreenType>("TwoD");
  const [rows, setRows] = useState(10);
  const [cols, setCols] = useState(12);

  // Designer State
  const [currentTool, setCurrentTool] = useState<number>(SeatMapCell.Regular);
  const [grid, setGrid] = useState<number[][]>([]);
  const [zoomLevel, setZoomLevel] = useState(1);
  const [fillRowIdx, setFillRowIdx] = useState("");
  const [fillColIdx, setFillColIdx] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Initialize or load grid
  useEffect(() => {
    if (initialData) {
      setCinemaId(initialData.cinemaId);
      setCode(initialData.code);
      const rawType = initialData.screenType;
      const typeStr = String(rawType || "");
      if (typeStr === "ThreeD" || typeStr === "1") {
        setScreenType("ThreeD");
      } else if (typeStr === "IMAX" || typeStr === "2") {
        setScreenType("IMAX");
      } else {
        setScreenType("TwoD");
      }
      setRows(initialData.rowCount || 10);
      setCols(initialData.columnCount || 12);

      if (initialData.seatMap) {
        try {
          const parsed =
            typeof initialData.seatMap === "string"
              ? JSON.parse(initialData.seatMap)
              : initialData.seatMap;
          if (Array.isArray(parsed) && parsed.length > 0) {
            setGrid(parsed);
            return;
          }
        } catch {
          // ignore fallback
        }
      }

      // Fallback grid
      const r = initialData.rowCount || 10;
      const c = initialData.columnCount || 12;
      setGrid(
        Array.from({ length: r }, () => Array(c).fill(SeatMapCell.Regular)),
      );
    } else {
      setCinemaId(defaultCinemaId || cinemas[0]?.id || "");
      setCode("");
      setScreenType("TwoD");
      setRows(10);
      setCols(12);
      setGrid(
        Array.from({ length: 10 }, () => Array(12).fill(SeatMapCell.Regular)),
      );
    }
    setZoomLevel(1);
  }, [initialData, isOpen, defaultCinemaId, cinemas]);

  const handleReinitGrid = () => {
    const r = Math.max(1, Math.min(25, Number(rows) || 10));
    const c = Math.max(1, Math.min(25, Number(cols) || 12));
    setRows(r);
    setCols(c);
    setGrid(
      Array.from({ length: r }, () => Array(c).fill(SeatMapCell.Regular)),
    );
  };

  // Toggle cell on designer grid
  const handleCellClick = (r: number, c: number) => {
    const totalCols = grid[0]?.length || cols;
    const newGrid = grid.map((row) => [...row]);
    const currentValue = newGrid[r][c];

    if (currentTool === SeatMapCell.Empty) {
      if (
        currentValue === SeatMapCell.SweetBox &&
        c + 1 < totalCols &&
        newGrid[r][c + 1] === SeatMapCell.SweetBoxGap
      ) {
        newGrid[r][c] = SeatMapCell.Empty;
        newGrid[r][c + 1] = SeatMapCell.Empty;
      } else if (
        currentValue === SeatMapCell.SweetBoxGap &&
        c - 1 >= 0 &&
        newGrid[r][c - 1] === SeatMapCell.SweetBox
      ) {
        newGrid[r][c] = SeatMapCell.Empty;
        newGrid[r][c - 1] = SeatMapCell.Empty;
      } else {
        newGrid[r][c] = SeatMapCell.Empty;
      }
    } else if (currentTool === SeatMapCell.SweetBox) {
      if (c + 1 >= totalCols) {
        warning("Không đủ khoảng trống để tạo Sweetbox tại mép ngoài cùng!");
        return;
      }

      if (
        newGrid[r][c] === SeatMapCell.SweetBox &&
        newGrid[r][c + 1] === SeatMapCell.SweetBoxGap
      ) {
        return;
      }

      if (
        newGrid[r][c] === SeatMapCell.SweetBoxGap &&
        c - 1 >= 0 &&
        newGrid[r][c - 1] === SeatMapCell.SweetBox
      ) {
        newGrid[r][c - 1] = SeatMapCell.Empty;
      }

      if (
        c - 1 >= 0 &&
        newGrid[r][c - 1] === SeatMapCell.SweetBox &&
        c < totalCols &&
        newGrid[r][c] === SeatMapCell.SweetBoxGap
      ) {
        newGrid[r][c - 1] = SeatMapCell.Empty;
        newGrid[r][c] = SeatMapCell.Empty;
      }

      if (
        newGrid[r][c + 1] === SeatMapCell.SweetBox &&
        c + 2 < totalCols &&
        newGrid[r][c + 2] === SeatMapCell.SweetBoxGap
      ) {
        newGrid[r][c + 1] = SeatMapCell.Empty;
        newGrid[r][c + 2] = SeatMapCell.Empty;
      }

      newGrid[r][c] = SeatMapCell.SweetBox;
      newGrid[r][c + 1] = SeatMapCell.SweetBoxGap;
    } else {
      if (
        newGrid[r][c] === SeatMapCell.SweetBox &&
        c + 1 < totalCols &&
        newGrid[r][c + 1] === SeatMapCell.SweetBoxGap
      ) {
        newGrid[r][c + 1] = SeatMapCell.Empty;
      }

      if (
        newGrid[r][c] === SeatMapCell.SweetBoxGap &&
        c - 1 >= 0 &&
        newGrid[r][c - 1] === SeatMapCell.SweetBox
      ) {
        newGrid[r][c - 1] = SeatMapCell.Empty;
      }

      newGrid[r][c] = currentTool;
    }

    setGrid(newGrid);
    setFillRowIdx(String(r + 1));
    setFillColIdx(String(c + 1));
  };

  // Quick fill row
  const handleFillRow = () => {
    const rowIdx = parseInt(fillRowIdx, 10) - 1;
    if (isNaN(rowIdx) || rowIdx < 0 || rowIdx >= grid.length) {
      toastError("Số hàng không hợp lệ!");
      return;
    }

    const newGrid = grid.map((row) => [...row]);
    const totalCols = newGrid[0]?.length || cols;

    if (currentTool === SeatMapCell.Empty) {
      for (let c = 0; c < totalCols; c++) {
        newGrid[rowIdx][c] = SeatMapCell.Empty;
      }
    } else if (currentTool === SeatMapCell.SweetBox) {
      for (let c = 0; c < totalCols - 1; c += 2) {
        newGrid[rowIdx][c] = SeatMapCell.SweetBox;
        newGrid[rowIdx][c + 1] = SeatMapCell.SweetBoxGap;
      }
      if (totalCols % 2 !== 0) {
        newGrid[rowIdx][totalCols - 1] = SeatMapCell.Empty;
      }
    } else {
      for (let c = 0; c < totalCols; c++) {
        newGrid[rowIdx][c] = currentTool;
      }
    }

    setGrid(newGrid);
  };

  // Quick fill column
  const handleFillCol = () => {
    const colIdx = parseInt(fillColIdx, 10) - 1;
    const totalCols = grid[0]?.length || cols;
    if (isNaN(colIdx) || colIdx < 0 || colIdx >= totalCols) {
      toastError("Số cột không hợp lệ!");
      return;
    }

    if (currentTool === SeatMapCell.SweetBox) {
      toastError("Không hỗ trợ đổ full cột đối với ghế Sweetbox!");
      return;
    }

    const newGrid = grid.map((row) => [...row]);
    for (let r = 0; r < newGrid.length; r++) {
      if (
        newGrid[r][colIdx] === SeatMapCell.SweetBox &&
        colIdx + 1 < totalCols &&
        newGrid[r][colIdx + 1] === SeatMapCell.SweetBoxGap
      ) {
        newGrid[r][colIdx + 1] = SeatMapCell.Empty;
      } else if (
        newGrid[r][colIdx] === SeatMapCell.SweetBoxGap &&
        colIdx - 1 >= 0 &&
        newGrid[r][colIdx - 1] === SeatMapCell.SweetBox
      ) {
        newGrid[r][colIdx - 1] = SeatMapCell.Empty;
      }
      newGrid[r][colIdx] = currentTool;
    }

    setGrid(newGrid);
  };

  // Count total seats
  const totalSeats = useMemo(() => {
    let count = 0;
    for (let r = 0; r < grid.length; r++) {
      for (let c = 0; c < (grid[r]?.length || 0); c++) {
        const val = grid[r][c];
        if (
          val === SeatMapCell.Regular ||
          val === SeatMapCell.VIP ||
          val === SeatMapCell.SweetBox
        ) {
          count++;
        }
      }
    }
    return count;
  }, [grid]);

  // Submit
  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!code.trim()) {
      toastError("Vui lòng nhập mã phòng chiếu.");
      return;
    }

    if (!cinemaId) {
      toastError("Vui lòng chọn rạp chiếu.");
      return;
    }

    if (totalSeats === 0) {
      toastError("Sơ đồ phòng phải có ít nhất 1 ghế!");
      return;
    }

    try {
      setIsSubmitting(true);
      const seatMapString = JSON.stringify(grid);

      if (isEdit) {
        const payload: UpdateScreenDto = {
          code: code.trim(),
          screenType,
          seatMap: seatMapString,
        };
        await onSubmit(payload);
      } else {
        const payload: CreateScreenDto = {
          cinemaId,
          code: code.trim(),
          screenType,
          seatMap: seatMapString,
        };
        await onSubmit(payload);
      }
      onClose();
    } catch {
      // error handled in caller
    } finally {
      setIsSubmitting(false);
    }
  };

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex flex-col bg-[#0b0e14] overflow-hidden">
      {/* Header Bar */}
      <div className="flex h-16 items-center justify-between border-b border-white/5 bg-[#0e121a] px-8 flex-shrink-0">
        <div className="flex items-center gap-3">
          <span
            className={`w-3 h-3 rounded-full ${
              isEdit
                ? "bg-secondary shadow-[0_0_10px_#00f4fe]"
                : "bg-primary shadow-[0_0_10px_#61b4fe]"
            }`}
          />
          <h3 className="font-headline font-bold text-xl text-on-surface">
            {isEdit
              ? `Cập nhật thiết kế phòng chiếu: ${initialData?.code}`
              : "Thiết kế phòng chiếu mới"}
          </h3>
        </div>

        <button
          type="button"
          onClick={onClose}
          className="flex h-9 w-9 items-center justify-center rounded-xl bg-white/5 text-slate-400 hover:bg-white/10 hover:text-white transition-colors"
        >
          <span className="material-symbols-outlined text-2xl">close</span>
        </button>
      </div>

      {/* Main Content Layout */}
      <div className="flex-1 overflow-y-auto p-6 lg:p-8 grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Left Side: Parameters Form */}
        <div className="rounded-2xl border border-white/5 bg-[#161a21] p-6 shadow-2xl self-start space-y-5">
          <div className="flex items-center gap-2 border-b border-white/5 pb-3">
            <span className="material-symbols-outlined text-primary text-base">
              settings
            </span>
            <h4 className="text-xs font-bold uppercase tracking-wider text-slate-200">
              Thông số phòng
            </h4>
          </div>

          <form onSubmit={handleSubmit} className="space-y-4 text-xs">
            {/* Cinema Selection */}
            <div className="space-y-1.5">
              <label className="font-semibold text-slate-300">
                Thuộc cụm rạp <span className="text-red-400">*</span>
              </label>
              <select
                disabled={isEdit}
                value={cinemaId}
                onChange={(e) => setCinemaId(e.target.value)}
                className="w-full h-10 px-3.5 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary disabled:opacity-50"
              >
                <option value="">-- Chọn cụm rạp --</option>
                {cinemas.map((c) => (
                  <option key={c.id} value={c.id} className="bg-[#1c2028]">
                    {c.name}
                  </option>
                ))}
              </select>
            </div>

            {/* Screen Code */}
            <div className="space-y-1.5">
              <label className="font-semibold text-slate-300">
                Mã / Tên phòng <span className="text-red-400">*</span>
              </label>
              <input
                type="text"
                required
                value={code}
                onChange={(e) => setCode(e.target.value)}
                placeholder="VD: Phòng 01, IMAX..."
                className="w-full h-10 px-3.5 rounded-xl bg-surface-container border border-white/10 text-on-surface placeholder:text-slate-500 focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              />
            </div>

            {/* Screen Type */}
            <div className="space-y-1.5">
              <label className="font-semibold text-slate-300">
                Loại phòng chiếu <span className="text-red-400">*</span>
              </label>
              <select
                value={screenType}
                onChange={(e) => setScreenType(e.target.value as ScreenType)}
                className="w-full h-10 px-3.5 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
              >
                <option value="TwoD" className="bg-[#1c2028]">
                  2D
                </option>
                <option value="ThreeD" className="bg-[#1c2028]">
                  3D
                </option>
                <option value="IMAX" className="bg-[#1c2028]">
                  IMAX
                </option>
              </select>
            </div>

            {/* Dimensions */}
            <div className="grid grid-cols-2 gap-3 pt-1">
              <div className="space-y-1.5">
                <label className="font-semibold text-slate-300">
                  Số hàng ghế
                </label>
                <input
                  type="number"
                  min={1}
                  max={25}
                  value={rows}
                  onChange={(e) => setRows(Number(e.target.value))}
                  className="w-full h-10 px-3.5 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>

              <div className="space-y-1.5">
                <label className="font-semibold text-slate-300">
                  Số cột ghế
                </label>
                <input
                  type="number"
                  min={1}
                  max={25}
                  value={cols}
                  onChange={(e) => setCols(Number(e.target.value))}
                  className="w-full h-10 px-3.5 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary"
                />
              </div>
            </div>

            <button
              type="button"
              onClick={handleReinitGrid}
              className="w-full h-10 rounded-xl bg-secondary/10 border border-secondary/30 text-secondary hover:bg-secondary/20 font-bold transition-all flex items-center justify-center gap-2"
            >
              <span className="material-symbols-outlined text-base">
                refresh
              </span>
              <span>Áp dụng kích thước mới</span>
            </button>

            {/* Tools */}
            <div className="border-t border-white/5 pt-4 space-y-2">
              <h5 className="font-bold text-slate-300 text-xs">
                Công cụ tạo loại ghế
              </h5>
              <div className="grid grid-cols-2 gap-2">
                <button
                  type="button"
                  onClick={() => setCurrentTool(SeatMapCell.Regular)}
                  className={`py-2 px-3 rounded-xl text-xs font-semibold flex items-center gap-2 transition-all ${
                    currentTool === SeatMapCell.Regular
                      ? "border-2 border-primary bg-primary/10 text-primary shadow-sm"
                      : "border border-white/5 bg-surface-container text-slate-400 hover:text-white"
                  }`}
                >
                  <span className="w-3 h-3 rounded-md bg-slate-600" />
                  <span>Regular</span>
                </button>

                <button
                  type="button"
                  onClick={() => setCurrentTool(SeatMapCell.VIP)}
                  className={`py-2 px-3 rounded-xl text-xs font-semibold flex items-center gap-2 transition-all ${
                    currentTool === SeatMapCell.VIP
                      ? "border-2 border-amber-400 bg-amber-500/10 text-amber-300 shadow-sm"
                      : "border border-white/5 bg-surface-container text-slate-400 hover:text-white"
                  }`}
                >
                  <span className="w-3 h-3 rounded-md bg-amber-500" />
                  <span>VIP</span>
                </button>

                <button
                  type="button"
                  onClick={() => setCurrentTool(SeatMapCell.SweetBox)}
                  className={`py-2 px-3 rounded-xl text-xs font-semibold flex items-center gap-2 transition-all ${
                    currentTool === SeatMapCell.SweetBox
                      ? "border-2 border-fuchsia-400 bg-fuchsia-500/10 text-fuchsia-300 shadow-sm"
                      : "border border-white/5 bg-surface-container text-slate-400 hover:text-white"
                  }`}
                >
                  <span className="w-3 h-3 rounded-md bg-fuchsia-500" />
                  <span>Sweetbox</span>
                </button>

                <button
                  type="button"
                  onClick={() => setCurrentTool(SeatMapCell.Empty)}
                  className={`py-2 px-3 rounded-xl text-xs font-semibold flex items-center gap-2 transition-all ${
                    currentTool === SeatMapCell.Empty
                      ? "border-2 border-slate-400 bg-white/10 text-slate-200 shadow-sm"
                      : "border border-white/5 bg-surface-container text-slate-400 hover:text-white"
                  }`}
                >
                  <span className="w-3 h-3 rounded-md border border-dashed border-slate-500" />
                  <span>Lối đi / Trống</span>
                </button>
              </div>
            </div>

            {/* Quick Fill Utility */}
            <div className="border-t border-white/5 pt-4 space-y-2">
              <h5 className="font-bold text-slate-300 text-xs">
                Tiện ích đổ nhanh theo công cụ
              </h5>
              <div className="flex items-center gap-2">
                <input
                  type="number"
                  min={1}
                  value={fillRowIdx}
                  onChange={(e) => setFillRowIdx(e.target.value)}
                  placeholder="Hàng (1...)"
                  className="w-24 h-9 px-3 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-primary focus:outline-none"
                />
                <button
                  type="button"
                  onClick={handleFillRow}
                  className="flex-1 h-9 px-3 rounded-xl bg-surface-container hover:bg-white/10 border border-white/5 font-semibold text-slate-300 transition-colors"
                >
                  Đổ full hàng
                </button>
              </div>

              <div className="flex items-center gap-2">
                <input
                  type="number"
                  min={1}
                  value={fillColIdx}
                  onChange={(e) => setFillColIdx(e.target.value)}
                  placeholder="Cột (1...)"
                  className="w-24 h-9 px-3 rounded-xl bg-surface-container border border-white/10 text-on-surface focus:border-primary focus:outline-none"
                />
                <button
                  type="button"
                  onClick={handleFillCol}
                  className="flex-1 h-9 px-3 rounded-xl bg-surface-container hover:bg-white/10 border border-white/5 font-semibold text-slate-300 transition-colors"
                >
                  Đổ full cột
                </button>
              </div>
            </div>

            {/* Note */}
            <div className="rounded-xl bg-surface-container p-3.5 text-[11px] text-slate-400 space-y-1">
              <p>💡 Click vào từng ô bên phải để đổi loại ghế.</p>
              <p>❤️ Ghế Sweetbox sẽ chiếm 2 ô liền kề.</p>
            </div>

            {/* Action buttons */}
            <div className="flex items-center justify-end gap-3 pt-4 border-t border-white/5">
              <button
                type="button"
                onClick={onClose}
                disabled={isSubmitting}
                className="h-10 px-5 rounded-xl border border-white/10 text-slate-300 hover:bg-white/5 font-semibold"
              >
                Hủy
              </button>
              <button
                type="submit"
                disabled={isSubmitting}
                className="h-10 px-6 rounded-xl bg-gradient-to-r from-primary to-primary-container text-on-primary font-bold shadow-lg shadow-primary/20 hover:brightness-110 active:scale-95 transition-all flex items-center gap-2"
              >
                {isSubmitting && (
                  <span className="material-symbols-outlined animate-spin text-sm">
                    progress_activity
                  </span>
                )}
                <span>{isEdit ? "Lưu thay đổi" : "Lưu phòng"}</span>
              </button>
            </div>
          </form>
        </div>

        {/* Right Side: Interactive Seat Designer Viewport */}
        <div className="lg:col-span-2 flex flex-col rounded-2xl border border-white/5 bg-[#161a21] p-6 lg:p-8 shadow-2xl justify-between min-h-[600px]">
          <div>
            {/* Screen Banner */}
            <div className="relative flex h-12 w-full max-w-xl mx-auto shrink-0 items-center justify-center overflow-hidden rounded-t-[50%] border-t-4 border-secondary bg-gradient-to-t from-transparent to-secondary/10 shadow-[0_-15px_30px_rgba(0,244,254,0.2)] mb-10">
              <span className="mt-2 font-headline text-xs uppercase tracking-[0.3em] text-secondary font-bold">
                MÀN HÌNH CHIẾU
              </span>
            </div>

            {/* Viewport Area */}
            <div className="flex items-center justify-center p-6 overflow-x-auto bg-[#0b0e14]/70 rounded-2xl border border-white/5 min-h-[440px]">
              <div
                style={{ transform: `scale(${zoomLevel})` }}
                className="origin-center transition-transform duration-100 p-4"
              >
                {grid.length > 0 && (
                  <div
                    className="grid gap-2 select-none"
                    style={{
                      gridTemplateColumns: `repeat(${
                        (grid[0]?.length || cols) + 2
                      }, 40px)`,
                    }}
                  >
                    {/* Header Row: Numbers */}
                    <div className="w-10 h-10 flex items-center justify-center text-xs font-bold text-slate-600 font-mono" />
                    {Array.from({ length: grid[0]?.length || cols }, (_, i) => (
                      <div
                        key={`col-${i + 1}`}
                        className="w-10 h-10 flex items-center justify-center text-xs font-bold text-slate-400 font-mono"
                      >
                        {i + 1}
                      </div>
                    ))}
                    <div className="w-10 h-10 flex items-center justify-center text-xs font-bold text-slate-600 font-mono" />

                    {/* Grid Rows */}
                    {grid.map((row, r) => {
                      const rowLetter = String.fromCharCode(65 + r);
                      const elements: React.ReactNode[] = [];

                      // Left Label
                      elements.push(
                        <div
                          key={`row-left-${r}`}
                          className="w-10 h-10 flex items-center justify-center text-sm font-bold text-slate-400 font-mono"
                        >
                          {rowLetter}
                        </div>,
                      );

                      // Seats in this row
                      for (let c = 0; c < row.length; c++) {
                        const cellVal = row[c];

                        if (cellVal === SeatMapCell.Empty) {
                          elements.push(
                            <div
                              key={`cell-${r}-${c}`}
                              onClick={() => handleCellClick(r, c)}
                              className="w-10 h-10 rounded-xl cursor-pointer hover:bg-white/10 border border-dashed border-white/5 transition-all"
                            />,
                          );
                          continue;
                        }

                        if (
                          cellVal === SeatMapCell.SweetBox &&
                          c + 1 < row.length &&
                          row[c + 1] === SeatMapCell.SweetBoxGap
                        ) {
                          elements.push(
                            <div
                              key={`cell-${r}-${c}`}
                              onClick={() => handleCellClick(r, c)}
                              className="col-span-2 h-10 rounded-xl cursor-pointer flex items-center justify-center font-bold text-fuchsia-200 bg-fuchsia-500/10 border border-fuchsia-300/40 text-[10px] hover:bg-fuchsia-500/20 transition-all shadow-sm"
                            >
                              {rowLetter}
                              {c + 1}-{rowLetter}
                              {c + 2}
                            </div>,
                          );
                          c++;
                          continue;
                        }

                        if (cellVal === SeatMapCell.SweetBoxGap) {
                          elements.push(
                            <div
                              key={`cell-${r}-${c}`}
                              onClick={() => handleCellClick(r, c)}
                              className="w-10 h-10 rounded-xl cursor-pointer hover:bg-white/10 border border-dashed border-white/5 transition-all"
                            />,
                          );
                          continue;
                        }

                        // Regular / VIP
                        const isVip = cellVal === SeatMapCell.VIP;
                        elements.push(
                          <div
                            key={`cell-${r}-${c}`}
                            onClick={() => handleCellClick(r, c)}
                            className={`w-10 h-10 rounded-xl cursor-pointer flex items-center justify-center font-bold text-[10px] transition-all shadow-sm ${
                              isVip
                                ? "bg-amber-500/10 text-amber-300 border border-amber-400/40 hover:bg-amber-500/20 shadow-[inset_0_0_8px_rgba(245,158,11,0.2)]"
                                : "bg-slate-800 text-slate-300 border border-white/10 hover:border-slate-500 hover:bg-slate-700"
                            }`}
                          >
                            {rowLetter}
                            {c + 1}
                          </div>,
                        );
                      }

                      // Right Label
                      elements.push(
                        <div
                          key={`row-right-${r}`}
                          className="w-10 h-10 flex items-center justify-center text-sm font-bold text-slate-400 font-mono"
                        >
                          {rowLetter}
                        </div>,
                      );

                      return elements;
                    })}
                  </div>
                )}
              </div>
            </div>
          </div>

          {/* Footer Bar: Stats & Zoom Controls */}
          <div className="border-t border-white/5 pt-4 mt-6 flex flex-col sm:flex-row items-center justify-between gap-4 text-xs text-slate-400">
            <div className="flex items-center gap-6">
              <span>
                Hàng:{" "}
                <strong className="text-on-surface font-mono">
                  {grid.length}
                </strong>
              </span>
              <span>
                Cột:{" "}
                <strong className="text-on-surface font-mono">
                  {grid[0]?.length || cols}
                </strong>
              </span>
              <span>
                Tổng số ghế:{" "}
                <strong className="text-primary font-mono text-sm font-bold">
                  {totalSeats}
                </strong>
              </span>
            </div>

            <div className="flex items-center gap-2">
              <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">
                Thu phóng:
              </span>
              <button
                type="button"
                onClick={() => setZoomLevel((z) => Math.max(0.4, z - 0.1))}
                className="w-8 h-8 rounded-lg bg-surface-container border border-white/10 flex items-center justify-center text-slate-400 hover:text-white"
              >
                <span className="material-symbols-outlined text-sm">
                  remove
                </span>
              </button>
              <button
                type="button"
                onClick={() => setZoomLevel(1)}
                className="px-3 h-8 rounded-lg bg-surface-container border border-white/10 flex items-center justify-center text-slate-400 hover:text-white text-[11px] font-mono font-bold"
              >
                {Math.round(zoomLevel * 100)}%
              </button>
              <button
                type="button"
                onClick={() => setZoomLevel((z) => Math.min(2, z + 0.1))}
                className="w-8 h-8 rounded-lg bg-surface-container border border-white/10 flex items-center justify-center text-slate-400 hover:text-white"
              >
                <span className="material-symbols-outlined text-sm">add</span>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};
