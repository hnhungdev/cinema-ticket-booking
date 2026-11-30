import React, { useState } from "react";
import type { RevenueChartDto } from "../types/Dashboard";

interface RevenueChartProps {
  chartData: RevenueChartDto;
  chartType: "bar" | "line";
}

export const RevenueChart: React.FC<RevenueChartProps> = ({
  chartData,
  chartType,
}) => {
  const [hoveredIndex, setHoveredIndex] = useState<number | null>(null);

  const { labels, data } = chartData;
  const maxVal = Math.max(...data, 1);
  const chartHeight = 220;
  const paddingBottom = 30;
  const paddingTop = 20;
  const usableHeight = chartHeight - paddingBottom - paddingTop;

  // Formatting currency in M (Millions)
  const formatYAxis = (val: number) => {
    if (val >= 1000000000) return (val / 1000000000).toFixed(1) + "B₫";
    if (val >= 1000000) return (val / 1000000).toFixed(0) + "M₫";
    if (val >= 1000) return (val / 1000).toFixed(0) + "K₫";
    return val.toString() + "₫";
  };

  // Generate grid lines
  const gridLinesCount = 4;
  const gridValues = Array.from({ length: gridLinesCount + 1 }, (_, i) => {
    return (maxVal / gridLinesCount) * (gridLinesCount - i);
  });

  // Calculate coordinates for SVG
  const totalPoints = data.length;
  const points = data.map((val, idx) => {
    const xPercent = totalPoints > 1 ? (idx / (totalPoints - 1)) * 100 : 50;
    const yPx = paddingTop + (1 - val / maxVal) * usableHeight;
    return { xPercent, yPx, val, label: labels[idx] };
  });

  // SVG path for line chart
  const pathD = points.reduce((acc, pt, idx) => {
    if (idx === 0) return `M 0,${pt.yPx} L ${pt.xPercent}%,${pt.yPx}`;
    // smooth curve
    const prev = points[idx - 1];
    const cp1x = prev.xPercent + (pt.xPercent - prev.xPercent) / 2;
    const cp2x = prev.xPercent + (pt.xPercent - prev.xPercent) / 2;
    return `${acc} C ${cp1x}%,${prev.yPx} ${cp2x}%,${pt.yPx} ${pt.xPercent}%,${pt.yPx}`;
  }, "");

  const areaD =
    points.length > 0
      ? `${pathD} L 100%,${chartHeight - paddingBottom} L 0,${chartHeight - paddingBottom} Z`
      : "";

  return (
    <div className="relative w-full h-[260px] select-none">
      {/* Background Grid Lines */}
      <div className="absolute inset-x-0 top-0 bottom-[30px] flex flex-col justify-between pointer-events-none">
        {gridValues.map((val, idx) => (
          <div
            key={idx}
            className="flex items-center w-full border-b border-white/[0.04] text-[10px] text-slate-500 font-mono"
          >
            <span className="w-14 text-right pr-2">{formatYAxis(val)}</span>
            <div className="flex-1"></div>
          </div>
        ))}
      </div>

      {/* Chart Canvas Area */}
      <div className="absolute left-14 right-2 top-0 bottom-0">
        {chartType === "bar" ? (
          /* BAR CHART */
          <div className="h-[220px] pt-5 flex items-end justify-between gap-2 px-2">
            {data.map((val, idx) => {
              const heightPercent = Math.max((val / maxVal) * 100, 3);
              const isHovered = hoveredIndex === idx;

              return (
                <div
                  key={idx}
                  onMouseEnter={() => setHoveredIndex(idx)}
                  onMouseLeave={() => setHoveredIndex(null)}
                  className="flex-1 h-full flex flex-col justify-end items-center group relative cursor-pointer"
                >
                  {/* Tooltip */}
                  {isHovered && (
                    <div className="absolute -top-10 z-30 bg-slate-900 border border-secondary/40 text-secondary text-[11px] font-bold font-mono px-2.5 py-1 rounded-lg shadow-xl whitespace-nowrap animate-in fade-in duration-150">
                      {val.toLocaleString()}₫
                    </div>
                  )}

                  {/* Bar */}
                  <div
                    style={{ height: `${heightPercent}%` }}
                    className={`w-full max-w-[42px] rounded-t-lg transition-all duration-300 relative ${
                      isHovered
                        ? "bg-gradient-to-t from-primary/80 to-secondary shadow-[0_0_15px_rgba(0,244,254,0.5)]"
                        : "bg-gradient-to-t from-primary/30 to-secondary/60 hover:from-primary/50 hover:to-secondary/80"
                    }`}
                  >
                    <div className="absolute inset-x-0 top-0 h-1 bg-white/40 rounded-t-lg"></div>
                  </div>
                </div>
              );
            })}
          </div>
        ) : (
          /* LINE CHART */
          <div className="relative h-[220px]">
            <svg
              className="w-full h-full overflow-visible"
              viewBox={`0 0 100 ${chartHeight}`}
              preserveAspectRatio="none"
            >
              <defs>
                <linearGradient id="lineGrad" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stopColor="#00f4fe" stopOpacity="0.35" />
                  <stop offset="100%" stopColor="#61b4fe" stopOpacity="0.0" />
                </linearGradient>
              </defs>

              {/* Gradient Area Fill */}
              <path d={areaD} fill="url(#lineGrad)" />

              {/* Main Curve */}
              <path
                d={pathD}
                fill="none"
                stroke="#00f4fe"
                strokeWidth="2.5"
                strokeLinecap="round"
                className="drop-shadow-[0_0_8px_rgba(0,244,254,0.5)]"
              />
            </svg>

            {/* Interactive Points on Line */}
            {points.map((pt, idx) => {
              const isHovered = hoveredIndex === idx;

              return (
                <div
                  key={idx}
                  style={{
                    left: `${pt.xPercent}%`,
                    top: `${pt.yPx}px`,
                  }}
                  onMouseEnter={() => setHoveredIndex(idx)}
                  onMouseLeave={() => setHoveredIndex(null)}
                  className="absolute -translate-x-1/2 -translate-y-1/2 p-2 cursor-pointer z-20 group"
                >
                  {/* Outer glow circle */}
                  <div
                    className={`rounded-full transition-all duration-200 ${
                      isHovered
                        ? "w-4 h-4 bg-secondary shadow-[0_0_12px_#00f4fe] scale-125"
                        : "w-2.5 h-2.5 bg-[#0b0e14] border-2 border-secondary"
                    }`}
                  ></div>

                  {/* Tooltip */}
                  {isHovered && (
                    <div className="absolute bottom-6 left-1/2 -translate-x-1/2 bg-slate-900 border border-secondary/40 text-secondary text-[11px] font-bold font-mono px-2.5 py-1 rounded-lg shadow-xl whitespace-nowrap z-30 animate-in fade-in duration-150">
                      {pt.val.toLocaleString()}₫
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        )}

        {/* X-Axis Labels */}
        <div className="h-[30px] flex items-center justify-between pt-2">
          {labels.map((lbl, idx) => (
            <span
              key={idx}
              className={`text-[10px] font-bold tracking-wider uppercase transition-colors text-center ${
                hoveredIndex === idx
                  ? "text-secondary font-extrabold"
                  : "text-slate-500"
              }`}
            >
              {lbl}
            </span>
          ))}
        </div>
      </div>
    </div>
  );
};
