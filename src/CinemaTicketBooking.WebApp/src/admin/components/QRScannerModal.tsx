import React, { useEffect, useRef, useState } from "react";
import type { AdminBookingItemDto } from "../types/BookingAdmin";
import { checkInBookingByCode } from "../apis/bookingAdminApi";
import { getApiErrorMessage } from "../../shared/apis/apiError";

interface QRScannerModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSuccess: (booking: AdminBookingItemDto) => void;
}

export const QRScannerModal: React.FC<QRScannerModalProps> = ({
  isOpen,
  onClose,
  onSuccess,
}) => {
  const [scanCode, setScanCode] = useState("");
  const [isProcessing, setIsProcessing] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [lastCheckedBooking, setLastCheckedBooking] =
    useState<AdminBookingItemDto | null>(null);

  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (isOpen) {
      setScanCode("");
      setErrorMessage(null);
      setLastCheckedBooking(null);
      setTimeout(() => inputRef.current?.focus(), 150);
    }
  }, [isOpen]);

  if (!isOpen) return null;

  const handleProcessScan = async (codeToScan: string) => {
    const code = codeToScan.trim();
    if (!code) {
      setErrorMessage("Vui lòng nhập hoặc quét mã vé.");
      return;
    }

    try {
      setIsProcessing(true);
      setErrorMessage(null);
      const res = await checkInBookingByCode(code);
      setLastCheckedBooking(res.booking);
      onSuccess(res.booking);
      setScanCode("");
    } catch (err: unknown) {
      const msg = getApiErrorMessage(
        err,
        "Không tìm thấy hoặc không thể soát vé này.",
      );
      setErrorMessage(msg);
      setLastCheckedBooking(null);
    } finally {
      setIsProcessing(false);
      setTimeout(() => inputRef.current?.focus(), 100);
    }
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    handleProcessScan(scanCode);
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/80 backdrop-blur-md overflow-y-auto animate-in fade-in duration-200">
      <div className="relative w-full max-w-lg rounded-3xl border border-white/10 bg-[#161a21] shadow-2xl my-8 overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-white/5 px-6 py-4">
          <div className="flex items-center gap-3">
            <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-secondary/20 text-secondary">
              <span className="material-symbols-outlined text-xl">
                qr_code_scanner
              </span>
            </span>
            <div>
              <h3 className="font-headline text-lg font-bold text-on-surface">
                CỔNG SOÁT VÉ NHANH
              </h3>
              <p className="text-xs text-on-surface-variant">
                Quét mã QR từ điện thoại hoặc máy quét mã vạch chuyên dụng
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

        {/* Body */}
        <div className="p-6 sm:p-8 space-y-6">
          {/* Animated Scanner Box */}
          <div className="relative rounded-2xl border-2 border-dashed border-secondary/40 bg-secondary/5 p-6 flex flex-col items-center justify-center text-center overflow-hidden min-h-[160px]">
            {/* Laser scanning line animation */}
            <div className="absolute inset-x-0 h-1 bg-gradient-to-r from-transparent via-[#00f4fe] to-transparent animate-bounce opacity-80 pointer-events-none"></div>

            <span className="material-symbols-outlined text-5xl text-secondary mb-2 animate-pulse">
              qr_code_2
            </span>
            <p className="text-sm font-bold text-slate-100">
              Sẵn sàng nhận tín hiệu quét mã QR / Barcode
            </p>
            <p className="text-[11px] text-slate-400 mt-1 max-w-xs">
              Đưa mã QR của khách trước đầu đọc hoặc nhập mã 10 ký tự bên dưới
            </p>
          </div>

          {/* Error Message */}
          {errorMessage && (
            <div className="flex items-center gap-2.5 p-3.5 rounded-xl bg-red-500/10 border border-red-500/30 text-red-300 text-xs animate-in shake">
              <span className="material-symbols-outlined text-lg flex-shrink-0">
                error
              </span>
              <span>{errorMessage}</span>
            </div>
          )}

          {/* Success Check-in Alert */}
          {lastCheckedBooking && (
            <div className="p-4 rounded-2xl bg-emerald-500/10 border border-emerald-500/30 text-emerald-300 text-xs space-y-1.5 animate-in zoom-in-95">
              <div className="flex items-center gap-2 font-bold text-sm text-emerald-400">
                <span className="material-symbols-outlined text-lg">
                  check_circle
                </span>
                <span>SOÁT VÉ THÀNH CÔNG!</span>
              </div>
              <p className="text-slate-200">
                Khách hàng: <strong>{lastCheckedBooking.customerName}</strong>
              </p>
              <p className="text-slate-300">
                Phim: <strong>{lastCheckedBooking.movieName}</strong> • Phòng{" "}
                <strong>{lastCheckedBooking.screenCode}</strong>
              </p>
              <p className="text-secondary font-mono font-bold">
                Ghế: {lastCheckedBooking.seats.map((s) => s.seatCode).join(", ")}
              </p>
            </div>
          )}

          {/* Form Input */}
          <form onSubmit={handleSubmit} className="space-y-3">
            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-slate-300 block">
                Mã Check-in / Mã đơn hàng
              </label>
              <div className="relative">
                <input
                  ref={inputRef}
                  type="text"
                  value={scanCode}
                  onChange={(e) => setScanCode(e.target.value)}
                  placeholder="VD: K9W3A7B2MZ hoặc BK20261121001"
                  disabled={isProcessing}
                  className="w-full rounded-xl border border-white/10 bg-surface-container py-3 pl-4 pr-12 text-sm font-mono tracking-wider text-on-surface placeholder:text-slate-500 focus:border-secondary focus:outline-none focus:ring-1 focus:ring-secondary uppercase"
                />
                <button
                  type="submit"
                  disabled={isProcessing || !scanCode.trim()}
                  className="absolute right-2 top-1/2 -translate-y-1/2 h-8 px-3 rounded-lg bg-secondary text-[#0a101d] font-bold text-xs hover:brightness-110 active:scale-95 transition-all disabled:opacity-40 flex items-center justify-center"
                >
                  {isProcessing ? (
                    <span className="material-symbols-outlined animate-spin text-sm">
                      progress_activity
                    </span>
                  ) : (
                    "Quét"
                  )}
                </button>
              </div>
            </div>
          </form>
        </div>

        {/* Footer */}
        <div className="flex items-center justify-end border-t border-white/5 px-6 py-4">
          <button
            type="button"
            onClick={onClose}
            className="rounded-xl border border-white/10 bg-white/5 px-5 py-2 text-xs font-bold text-slate-300 hover:bg-white/10 transition-colors"
          >
            Đóng cửa sổ
          </button>
        </div>
      </div>
    </div>
  );
};

export default QRScannerModal;

