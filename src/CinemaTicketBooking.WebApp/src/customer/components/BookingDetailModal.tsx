import * as Dialog from "@radix-ui/react-dialog";
import QRCode from "qrcode";
import { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
  formatCurrency,
  formatDate,
  formatDateTime,
  formatTime,
} from "../../shared/helpers/formatHelper";
import {
  downloadCheckinPassPdf,
  type CheckinTicketPdfInfo,
} from "../../shared/lib/checkinPdf";
import {
  normalizeBookingStatus,
  normalizePaymentStatus,
  type BookingDetailsDto,
} from "../types/Booking";
import { getApiErrorMessage } from "../../shared/apis/apiError";

const neonText = { textShadow: "0 0 8px rgba(0, 244, 254, 0.5)" } as const;

type BookingDetailModalProps = {
  bookingId: string | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  fetchBookingDetails: (id: string) => Promise<BookingDetailsDto>;
  onCancelBooking?: (id: string) => Promise<void>;
};

export function BookingDetailModal({
  bookingId,
  open,
  onOpenChange,
  fetchBookingDetails,
  onCancelBooking,
}: BookingDetailModalProps) {
  const navigate = useNavigate();
  const [details, setDetails] = useState<BookingDetailsDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [qrImageBase64, setQrImageBase64] = useState<string | null>(null);
  const [isCanceling, setIsCanceling] = useState(false);
  const [downloading, setDownloading] = useState(false);

  // Sync state khi bookingId hoặc open thay đổi
  const [prevBookingId, setPrevBookingId] = useState(bookingId);
  const [prevOpen, setPrevOpen] = useState(open);

  if (bookingId !== prevBookingId || open !== prevOpen) {
    setPrevBookingId(bookingId);
    setPrevOpen(open);
    if (open && bookingId) {
      setLoading(true);
      setError(null);
      setQrImageBase64(null);
      setDetails(null);
    } else if (!open) {
      setDetails(null);
      setQrImageBase64(null);
      setLoading(false);
      setError(null);
    }
  }

  // 1. Fetch dữ liệu chi tiết khi mở Modal
  useEffect(() => {
    if (open && bookingId) {
      let cancelled = false;
      fetchBookingDetails(bookingId)
        .then((data) => {
          if (!cancelled) {
            setDetails(data);
            setLoading(false);
          }
        })
        .catch((error: unknown) => {
          if (!cancelled) {
            setError(
              getApiErrorMessage(
                error,
                "Không thể tải thông tin chi tiết đơn hàng.",
              ),
            );
            setLoading(false);
          }
        });
      return () => {
        cancelled = true;
      };
    }
  }, [open, bookingId, fetchBookingDetails]);

  // 2. Tạo hình ảnh mã QR khi có checkinQrCode (Trạng thái Confirmed / CheckedIn)
  useEffect(() => {
    const qrCode = details?.checkinQrCode;
    if (
      qrCode &&
      (details?.status === "Confirmed" || details?.status === "CheckedIn")
    ) {
      QRCode.toDataURL(qrCode, {
        width: 320,
        margin: 2,
        errorCorrectionLevel: "M",
      })
        .then((url) => setQrImageBase64(url))
        .catch((err) => {
          console.error("Lỗi tạo mã QR:", err);
          setQrImageBase64(null);
        });
    }
  }, [details]);

  // 3. Tải file PDF Vé
  const onDownloadPdf = useCallback(async () => {
    if (!details) return;
    setDownloading(true);
    try {
      const seatCodes = details.tickets?.map((t) => t.seatCode) ?? [];
      const info: CheckinTicketPdfInfo = {
        bookingId: details.checkinQrCode || details.bookingCode,
        movie: details.movieName,
        screen: details.screenCode,
        cinema: details.cinemaName,
        startAt: `${formatDateTime(details.showTimeStartAt)}`,
        seats: seatCodes.join(", "),
        finalAmount: details.totalAmount,
        concessions: details.concessions.map((c) => ({
          name: c.name,
          quantity: c.quantity,
          amount: c.amount,
        })),
      };
      await downloadCheckinPassPdf(info);
    } finally {
      setDownloading(false);
    }
  }, [details]);

  // 4. Xử lý Hủy đơn vé
  const handleCancel = async () => {
    if (!bookingId || !onCancelBooking) return;
    if (!window.confirm("Bạn có chắc chắn muốn hủy đơn đặt vé này?")) return;

    setIsCanceling(true);
    try {
      await onCancelBooking(bookingId);
      onOpenChange(false);
    } catch (error) {
      alert(
        getApiErrorMessage(error, "Hủy đơn hàng thất bại. Vui lòng thử lại!"),
      );
    } finally {
      setIsCanceling(false);
    }
  };

  const bookingStatus = details ? normalizeBookingStatus(details.status) : null;
  const paymentStatus = details
    ? normalizePaymentStatus(details.paymentStatus)
    : null;
  const seatCodesList = details?.tickets?.map((t) => t.seatCode) ?? [];

  return (
    <Dialog.Root open={open} onOpenChange={onOpenChange}>
      <Dialog.Portal>
        <Dialog.Overlay className="auth-modal-overlay fixed inset-0 z-[90] bg-black/80 backdrop-blur-md animate-fadeIn" />
        <Dialog.Content className="auth-modal-content fixed left-1/2 top-1/2 z-[100] max-h-[92vh] w-[95vw] max-w-2xl -translate-x-1/2 -translate-y-1/2 overflow-y-auto rounded-2xl border border-outline-variant/30 bg-surface-container-low p-5 text-on-surface shadow-2xl focus:outline-none [scrollbar-width:none] [-ms-overflow-style:none] [&::-webkit-scrollbar]:hidden sm:p-8 animate-scaleIn">
          {/* Nút Đóng */}
          <Dialog.Close
            className="absolute right-4 top-4 z-20 rounded-full bg-surface-container-highest/60 p-1 text-on-surface-variant transition-all hover:bg-surface-container-highest hover:text-secondary sm:right-6 sm:top-6"
            aria-label="Đóng"
          >
            <span className="material-symbols-outlined text-2xl sm:text-3xl">
              close
            </span>
          </Dialog.Close>

          {/* Tiêu đề Modal */}
          <Dialog.Title className="font-headline text-2xl font-bold text-on-surface sm:text-3xl">
            Chi tiết vé xem phim
          </Dialog.Title>

          {/* Loading State */}
          {loading ? (
            <div className="flex min-h-[300px] flex-col items-center justify-center gap-3 py-12 text-on-surface-variant">
              <span className="h-10 w-10 animate-spin rounded-full border-2 border-secondary border-t-transparent" />
              <p className="text-sm font-medium">
                Đang tải thông tin chi tiết vé...
              </p>
            </div>
          ) : error ? (
            /* Error State */
            <div className="my-8 rounded-xl border border-rose-500/30 bg-rose-500/10 p-6 text-center text-sm text-rose-200">
              <span className="material-symbols-outlined mb-2 text-4xl text-rose-400">
                error
              </span>
              <p>{error}</p>
            </div>
          ) : details && bookingStatus ? (
            /* Content Container */
            <div className="mt-6 space-y-6">
              {/* Mã đơn & Trạng thái (Đơn hàng & Thanh toán) */}
              <div className="flex flex-wrap items-center justify-between gap-3 border-b border-outline-variant/20 pb-4">
                <div>
                  <p className="font-label text-xs uppercase tracking-widest text-on-surface-variant">
                    Mã đơn hàng
                  </p>
                  <p className="font-mono text-xl font-bold text-primary">
                    {details.bookingCode}
                  </p>
                </div>

                <div className="flex flex-wrap gap-2">
                  {/* Trạng thái Đơn hàng */}
                  {/* <span
                    className={`rounded-full border px-3 py-1 text-xs font-bold ${bookingStatus.className}`}
                  >
                    {bookingStatus.label}
                  </span> */}

                  {/* Trạng thái Thanh toán (Áp dụng normalizePaymentStatus) */}
                  {paymentStatus && (
                    <span
                      className={`inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-bold ${paymentStatus.className}`}
                    >
                      <span className="material-symbols-outlined text-sm">
                        {paymentStatus.icon}
                      </span>
                      {paymentStatus.label}
                    </span>
                  )}
                </div>
              </div>

              {/* MÃ QR CHECK-IN & NÚT TẢI PDF CĂN GIỮA */}
              {(details.status === "Confirmed" ||
                details.status === "CheckedIn") && (
                <div className="flex flex-col items-center justify-center gap-4 text-center">
                  <div className="group relative w-full max-w-xs">
                    <div
                      className="absolute inset-0 rounded-full bg-secondary opacity-15 blur-[50px]"
                      aria-hidden
                    />
                    <div className="relative z-10 flex flex-col items-center justify-center rounded-2xl border-2 border-outline-variant/30 bg-surface-container-highest/40 p-5 backdrop-blur-xl transition-colors group-hover:border-secondary/40">
                      {qrImageBase64 ? (
                        <>
                          <div className="my-2 aspect-square w-full max-w-[13rem] rounded-xl bg-white p-2 shadow-lg">
                            <img
                              src={qrImageBase64}
                              alt="Check-in QR Code"
                              className="h-full w-full object-contain"
                            />
                          </div>
                          <p className="font-label mt-2 text-xs uppercase tracking-widest text-on-surface-variant">
                            Mã Check-in
                          </p>
                          <p className="font-headline text-lg font-bold tracking-widest text-on-surface sm:text-xl">
                            {details.checkinQrCode}
                          </p>
                        </>
                      ) : (
                        <div className="py-8 text-center text-sm text-on-surface-variant">
                          <span className="h-8 w-8 animate-spin rounded-full border-2 border-secondary border-t-transparent" />
                          <p className="mt-2 text-xs">
                            Đang tạo mã QR Check-in...
                          </p>
                        </div>
                      )}
                    </div>
                  </div>

                  {/* Nút Tải PDF vé ngay dưới ô QR - Căn giữa */}
                  <button
                    type="button"
                    disabled={downloading}
                    onClick={() => {
                      void onDownloadPdf();
                    }}
                    className="flex items-center justify-center gap-2 rounded-xl border border-outline-variant/40 bg-transparent px-6 py-2.5 text-xs font-bold text-primary transition-colors hover:bg-primary/10 disabled:opacity-40"
                  >
                    {downloading ? (
                      <span className="h-4 w-4 animate-spin rounded-full border-2 border-primary border-t-transparent" />
                    ) : (
                      <span className="material-symbols-outlined text-base">
                        download
                      </span>
                    )}
                    Tải PDF vé
                  </button>
                </div>
              )}

              {/* Thông tin Phim & Rạp */}
              <div className="relative overflow-hidden rounded-xl border border-white/5 bg-surface-container-highest/40 p-5 shadow-sm backdrop-blur-xl sm:p-6">
                <div className="flex flex-col gap-4 sm:flex-row sm:items-start">
                  {details.movieThumbnailUrl && (
                    <img
                      src={details.movieThumbnailUrl}
                      alt={details.movieName}
                      className="h-28 w-20 flex-shrink-0 rounded-lg object-cover shadow-md"
                    />
                  )}
                  <div className="flex-grow space-y-3">
                    <div>
                      <h3 className="font-headline text-xl font-bold text-on-surface sm:text-2xl">
                        {details.movieName}
                      </h3>
                      {details.cinemaName && (
                        <p className="font-body mt-1 flex items-center gap-1.5 text-sm text-primary-dim">
                          <span className="material-symbols-outlined text-sm">
                            location_on
                          </span>
                          {details.cinemaName}
                        </p>
                      )}
                    </div>

                    <div className="grid grid-cols-2 gap-3 pt-2 sm:grid-cols-3">
                      <div>
                        <p className="font-label text-xs uppercase tracking-widest text-on-surface-variant">
                          Ngày chiếu
                        </p>
                        <p className="font-body font-semibold text-on-surface text-sm">
                          {formatDate(details.showTimeDate)}
                        </p>
                      </div>
                      <div>
                        <p className="font-label text-xs uppercase tracking-widest text-on-surface-variant">
                          Giờ chiếu
                        </p>
                        <p className="font-body font-semibold text-on-surface text-sm">
                          {formatTime(details.showTimeStartAt)}
                        </p>
                      </div>
                      <div>
                        <p className="font-label text-xs uppercase tracking-widest text-on-surface-variant">
                          Phòng chiếu
                        </p>
                        <p className="font-body font-semibold text-on-surface text-sm">
                          {details.screenCode}
                        </p>
                      </div>
                    </div>
                  </div>
                </div>

                {/* Danh sách Ghế */}
                <div className="mt-4 border-t border-outline-variant/20 pt-4">
                  <p className="font-label mb-2 text-xs uppercase tracking-widest text-on-surface-variant">
                    Ghế đã chọn ({seatCodesList.length})
                  </p>
                  <p
                    className="font-body font-bold text-secondary text-base sm:text-lg"
                    style={neonText}
                  >
                    {seatCodesList.length > 0
                      ? seatCodesList.join(", ")
                      : "N/A"}
                  </p>
                </div>
              </div>

              {/* Bắp nước / Combo Đi kèm */}
              {details.concessions && details.concessions.length > 0 && (
                <div className="rounded-xl border border-outline-variant/20 bg-surface-container-highest/20 p-4">
                  <p className="font-label mb-3 text-xs uppercase tracking-widest text-on-surface-variant">
                    Bắp nước & Dịch vụ
                  </p>
                  <div className="space-y-2">
                    {details.concessions.map((c) => (
                      <div
                        key={c.concessionId}
                        className="flex items-center justify-between text-xs sm:text-sm"
                      >
                        <span className="text-on-surface-variant">
                          {c.name}{" "}
                          <strong className="font-bold text-primary">
                            x{c.quantity}
                          </strong>
                        </span>
                        <span className="font-semibold text-on-surface">
                          {formatCurrency(c.amount)}
                        </span>
                      </div>
                    ))}
                  </div>
                </div>
              )}

              {/* Tổng thanh toán sang bên phải */}
              <div className="flex items-end justify-end border-t border-outline-variant/20 pt-4 text-right">
                <div>
                  <p className="font-label text-xs uppercase tracking-widest text-on-surface-variant">
                    Tổng tiền thanh toán
                  </p>
                  <p
                    className="font-headline text-2xl font-bold text-secondary sm:text-3xl"
                    style={neonText}
                  >
                    {formatCurrency(details.totalAmount)}
                  </p>
                </div>
              </div>

              <div className="flex flex-wrap items-center justify-end gap-2 border-t border-outline-variant/20 pt-4">
                {(details.canRetryPayment ||
                  (details.status === "Pending" &&
                    details.paymentStatus === "Pending" &&
                    Boolean(details.paymentUrl))) && (
                  <button
                    type="button"
                    onClick={() => {
                      onOpenChange(false);
                      if (
                        details.paymentStatus === "Pending" &&
                        details.paymentUrl
                      ) {
                        window.location.assign(details.paymentUrl);
                      } else {
                        navigate(`/retry-payment?bookingId=${details.bookingId}`);
                      }
                    }}
                    className="flex items-center justify-center gap-1.5 rounded-lg bg-primary px-3 py-1.5 font-headline text-xs font-bold uppercase tracking-wider text-on-primary transition-all hover:shadow-[0_0_12px_rgba(0,244,254,0.4)] active:scale-95"
                  >
                    <span className="material-symbols-outlined text-base">
                      payments
                    </span>
                    Thanh toán ngay
                  </button>
                )}

                {details.status === "Pending" && onCancelBooking && (
                  <button
                    type="button"
                    disabled={isCanceling}
                    onClick={handleCancel}
                    className="flex items-center justify-center gap-1.5 rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-1.5 font-headline text-xs font-bold uppercase tracking-wider text-rose-300 transition-colors hover:bg-rose-500/20 active:scale-95 disabled:opacity-50"
                  >
                    <span className="material-symbols-outlined text-base">
                      cancel
                    </span>
                    {isCanceling ? "Đang hủy..." : "Hủy đơn vé"}
                  </button>
                )}

                <button
                  type="button"
                  onClick={() => onOpenChange(false)}
                  className="flex items-center justify-center gap-1.5 rounded-lg border border-outline-variant/30 px-3 py-1.5 font-headline text-xs font-bold uppercase tracking-wider text-on-surface-variant transition-colors hover:bg-white/5 active:scale-95"
                >
                  <span className="material-symbols-outlined text-base">
                    close
                  </span>
                  Đóng
                </button>
              </div>
            </div>
          ) : null}
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}
