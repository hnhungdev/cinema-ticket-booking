import { isAxiosError } from "axios";
import { useCallback, useEffect, useMemo, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import QRCode from "qrcode";
import { usePaymentResult } from "../hooks";

import {
  downloadCheckinPassPdf,
  type CheckinTicketPdfInfo,
} from "../../shared/lib/checkinPdf";
import AuthModal from "../components/AuthModal";
import { useAuthStore } from "../../shared/stores/auth-store";
import { getApiErrorMessage } from "../../shared/apis/apiError";
import {
  formatCurrency,
  formatDate,
  formatTime,
} from "../../shared/helpers/formatHelper";

const neonText = { textShadow: "0 0 8px rgba(0, 244, 254, 0.5)" } as const;

function PaymentResult() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();

  const isAuthenticated = useAuthStore((state) => state.isAuthenticated);
  const userId = useAuthStore((state) => state.user?.id);
  const [isAuthModalOpen, setIsAuthModalOpen] = useState(false);

  const txnRef = searchParams.get("txnRef");

  const {
    data: result,
    isLoading: resultLoading,
    isError: resultIsError,
    error: queryError,
  } = usePaymentResult(txnRef, userId);

  useEffect(() => {
    if (
      result &&
      result.canRetry
    ) {
      navigate(`/retry-payment?bookingId=${result.bookingId}`, {
        replace: true,
      });
    }
  }, [result, navigate]);

  const error = useMemo(() => {
    if (!txnRef) return "Không tìm thấy mã giao dịch thanh toán.";
    if (!isAuthenticated) {
      return "Đăng nhập để xem kết quả thanh toán và mã check-in.";
    }
    if (resultIsError) {
      if (isAxiosError(queryError) && queryError.response?.status === 404) {
        return "Không tìm thấy thông tin giao dịch.";
      }
      return getApiErrorMessage(
        queryError,
        "Không thể tải kết quả thanh toán. Vui lòng thử lại.",
      );
    }
    return null;
  }, [txnRef, isAuthenticated, resultIsError, queryError]);

  const loading = resultLoading && !result;
  const [qrCodeDataUrl, setQrCodeDataUrl] = useState<string | null>(null);
  const [downloading, setDownloading] = useState(false);

  // 4. Tạo mã QR khi có checkInCode
  useEffect(() => {
    if (!result?.checkInCode) return;

    let isMounted = true;
    QRCode.toDataURL(result.checkInCode, {
      width: 400,
      margin: 2,
      errorCorrectionLevel: "M",
    })
      .then((url) => {
        if (isMounted) setQrCodeDataUrl(url);
      })
      .catch(() => {
        if (isMounted) setQrCodeDataUrl(null);
      });

    return () => {
      isMounted = false;
    };
  }, [result?.checkInCode]);

  // 5. Tải file PDF Vé
  const onDownloadPdf = useCallback(async () => {
    if (!result) return;
    setDownloading(true);
    try {
      const info: CheckinTicketPdfInfo = {
        bookingId: result.bookingId,
        movie: result.movieName,
        screen: result.screenCode,
        cinema: result.cinemaName,
        startAt: `${formatDate(result.showDate)} ${result.startTime}`,
        seats: result.seats.join(", "),
        finalAmount: result.totalPrice,
      };
      await downloadCheckinPassPdf(info);
    } finally {
      setDownloading(false);
    }
  }, [result]);

  const isSuccess =
    result?.paymentStatus === "Success" ||
    result?.bookingStatus === "Success" ||
    result?.bookingStatus === "Confirmed" ||
    result?.bookingStatus === "CheckedIn";

  // ── Render layout chuẩn ───────────────────────────────────────────
  return (
    <main className="relative flex min-h-screen flex-grow flex-col items-center overflow-x-hidden bg-background pb-28 pt-24 text-on-background sm:px-8 sm:pt-28 md:pb-12">
      <div className="mx-auto flex w-full max-w-4xl flex-col items-center p-4 sm:p-6">
        {/* Nút quay lại trên Mobile */}
        <div className="mb-4 flex w-full justify-start md:mb-6 md:hidden">
          <Link
            to="/"
            className="font-label flex items-center gap-2 text-on-surface-variant transition-colors hover:text-on-background"
          >
            <span className="material-symbols-outlined">arrow_back</span>
            <span>Quay lại</span>
          </Link>
        </div>

        {/* Tiêu đề trang */}
        <div className="mb-6 w-full text-center md:mb-8">
          <h1
            className={`font-headline mb-2 text-4xl font-bold tracking-tight sm:text-5xl ${
              isSuccess ? "text-secondary" : "text-on-background"
            }`}
          >
            {isSuccess ? "Thanh toán thành công" : "Kết quả thanh toán"}
          </h1>
          <p className="font-body text-lg text-on-surface-variant">
            {isSuccess
              ? "Vé của bạn đã sẵn sàng."
              : "Kiểm tra lại thông tin hoặc tài khoản của bạn."}
          </p>
        </div>

        {/* Khi bị lỗi hoặc chưa có kết quả */}
        {(error || (!loading && !result)) && (
          <div className="w-full max-w-md rounded-xl border border-outline-variant/20 bg-surface-container-highest/40 p-6 text-center backdrop-blur-xl">
            <p className="text-on-surface-variant">
              {error ?? "Không thể tìm thấy thông tin đơn hàng."}
            </p>
            <Link
              to="/"
              className="mt-6 inline-flex items-center justify-center gap-2 rounded-sm bg-primary px-8 py-3 font-headline font-bold text-on-primary"
            >
              Về trang chủ
            </Link>
            {!isAuthenticated && txnRef && (
              <button
                type="button"
                onClick={() => setIsAuthModalOpen(true)}
                className="mt-3 inline-flex w-full items-center justify-center rounded-sm border border-secondary/40 px-8 py-3 font-headline font-bold text-secondary hover:bg-secondary/10"
              >
                Đăng nhập để xem vé
              </button>
            )}
          </div>
        )}

        {/* Đang tải */}
        {loading && (
          <div className="flex flex-col items-center gap-3 py-12 text-on-surface-variant">
            <span className="h-10 w-10 animate-spin rounded-full border-2 border-secondary border-t-transparent" />
            <p className="text-sm font-medium">Đang tải thông tin vé…</p>
          </div>
        )}

        {/* Giao diện 2 Cột khi Thành Công */}
        {!loading && result && isSuccess && (
          <div className="relative grid w-full grid-cols-1 items-start gap-8 md:grid-cols-2">
            {/* Cột Trái: Thông tin Vé & Phim */}
            <div className="order-2 flex min-h-0 w-full min-w-0 flex-col gap-6 md:order-1">
              <div className="relative overflow-hidden rounded-xl border border-white/5 bg-surface-container-highest/40 p-6 shadow-[0_0_0_1px_rgba(69,72,79,0.2)] backdrop-blur-xl sm:p-6">
                <div className="absolute right-0 top-0 p-4 opacity-10">
                  <span className="material-symbols-outlined text-9xl text-secondary">
                    movie
                  </span>
                </div>
                <h2 className="font-headline relative z-10 mb-1 text-2xl font-bold sm:text-3xl">
                  {result.movieName}
                </h2>
                {result.cinemaName && (
                  <p className="font-body relative z-10 mb-6 flex items-center gap-2 text-sm text-primary-dim">
                    <span className="material-symbols-outlined text-sm">
                      location_on
                    </span>
                    {result.cinemaName}
                  </p>
                )}

                {!loading && result && !isSuccess && !error && !result.canRetry && (
                  <div className="w-full max-w-md rounded-xl border border-rose-500/20 bg-rose-500/5 p-6 text-center">
                    <p className="font-headline text-xl font-semibold text-on-background">
                      Giao dịch chưa hoàn tất
                    </p>
                    <p className="mt-2 text-sm text-on-surface-variant">
                      {result.bookingStatus === "Pending"
                        ? "Lần thanh toán này đã kết thúc. Vui lòng kiểm tra đơn đặt vé để tiếp tục nếu vẫn còn thời gian."
                        : "Đơn đặt vé đã hết hạn. Vui lòng chọn suất chiếu khác để tạo đơn mới."}
                    </p>
                    {result.bookingStatus !== "Pending" && (
                      <Link
                        to="/showtimes"
                        className="mt-6 inline-flex items-center justify-center rounded-sm bg-primary px-8 py-3 font-headline font-bold text-on-primary"
                      >
                        Chọn suất chiếu khác
                      </Link>
                    )}
                  </div>
                )}
                <div className="relative z-10 mb-6 grid grid-cols-2 gap-4">
                  <div>
                    <p className="font-label mb-1 text-xs uppercase tracking-widest text-on-surface-variant">
                      Ngày
                    </p>
                    <p className="font-body font-semibold text-on-surface">
                      {formatDate(result.showDate)}
                    </p>
                  </div>
                  <div>
                    <p className="font-label mb-1 text-xs uppercase tracking-widest text-on-surface-variant">
                      Giờ
                    </p>
                    <p className="font-body font-semibold text-on-surface">
                      {formatTime(result.startTime)}
                    </p>
                  </div>
                  <div>
                    <p className="font-label mb-1 text-xs uppercase tracking-widest text-on-surface-variant">
                      Phòng
                    </p>
                    <p className="font-body font-semibold text-on-surface">
                      {result.screenCode}
                    </p>
                  </div>
                  <div>
                    <p className="font-label mb-1 text-xs uppercase tracking-widest text-on-surface-variant">
                      Ghế
                    </p>
                    <p
                      className="font-body font-semibold text-secondary"
                      style={neonText}
                    >
                      {result.seats.join(", ")}
                    </p>
                  </div>
                </div>

                {/* Tổng thanh toán */}
                <div className="relative z-10 mt-4 flex items-end justify-between border-t border-outline-variant/30 pt-4">
                  <div>
                    <p className="font-label mb-1 text-xs uppercase tracking-widest text-on-surface-variant">
                      Tổng thanh toán
                    </p>
                    <p
                      className="font-headline text-3xl font-bold text-secondary"
                      style={neonText}
                    >
                      {formatCurrency(result.totalPrice)}
                    </p>
                  </div>
                  <div className="flex items-center gap-2 rounded-sm border border-outline-variant/20 bg-surface-container-low px-3 py-1">
                    <span className="material-symbols-outlined text-sm text-primary">
                      check_circle
                    </span>
                    <span className="font-label text-xs">Đã xác nhận</span>
                  </div>
                </div>
              </div>

              {/* Nút Tải PDF */}
              <button
                type="button"
                disabled={downloading}
                onClick={() => {
                  void onDownloadPdf();
                }}
                className="font-body flex w-full items-center justify-center gap-2 rounded-xl border border-outline-variant/40 bg-transparent py-4 font-bold text-primary transition-colors hover:bg-primary/10 disabled:cursor-not-allowed disabled:opacity-40"
              >
                {downloading ? (
                  <span
                    className="inline-block h-5 w-5 animate-spin rounded-lg border-2 border-primary border-t-transparent"
                    aria-hidden
                  />
                ) : (
                  <span className="material-symbols-outlined">download</span>
                )}
                Tải PDF vé
              </button>

              {/* Đăng nhập hoặc Điều hướng */}
              {!isAuthenticated ? (
                <div className="flex flex-col items-center justify-center rounded-xl border border-secondary/20 bg-secondary/5 p-5 text-center">
                  <p className="mb-4 text-sm text-on-surface-variant">
                    Đăng nhập để có thể xem lại lịch sử đặt vé dễ dàng hơn.
                  </p>
                  <button
                    type="button"
                    onClick={() => setIsAuthModalOpen(true)}
                    className="inline-flex h-12 w-full items-center justify-center rounded-xl border border-secondary/40 bg-secondary/10 px-6 font-headline text-sm font-bold text-secondary transition-all hover:bg-secondary/20 hover:shadow-[0_0_20px_rgba(0,244,254,0.2)]"
                  >
                    Đăng nhập / Đăng ký
                  </button>
                  <Link
                    to="/"
                    className="mt-4 text-xs text-on-surface-variant hover:text-secondary hover:underline"
                  >
                    Tiếp tục với tư cách khách
                  </Link>
                </div>
              ) : (
                <Link
                  to="/"
                  className="inline-flex h-14 items-center justify-center rounded-xl border border-outline-variant/30 px-8 py-3 font-headline text-sm font-semibold text-on-surface-variant transition-colors hover:border-secondary/40 hover:text-secondary"
                >
                  Về trang chủ
                </Link>
              )}
            </div>

            {/* Cột Phải: Khung Mã QR Code */}
            <div className="order-1 w-full self-start md:order-2">
              <div className="group relative mx-auto w-full max-w-sm cursor-default md:ml-auto">
                <div
                  className="absolute inset-0 rounded-full bg-secondary opacity-20 blur-[60px] transition-opacity duration-500 group-hover:opacity-40"
                  aria-hidden
                />
                <div className="relative z-10 flex w-full flex-col overflow-hidden rounded-xl border-2 border-outline-variant/30 bg-surface-container-highest/40 backdrop-blur-xl transition-colors duration-300 group-hover:border-secondary/50 sm:p-4">
                  {qrCodeDataUrl ? (
                    <>
                      <div className="mx-auto my-8 aspect-square w-full max-w-[15.5rem] bg-white sm:max-w-[16rem]">
                        <div className="relative grid h-full min-h-0 w-full place-items-center">
                          <img
                            src={qrCodeDataUrl}
                            alt="Mã QR check-in"
                            className="max-h-full max-w-full object-contain"
                          />
                          <div
                            className="pointer-events-none absolute inset-0 bg-gradient-to-b from-transparent via-secondary/30 to-transparent opacity-50"
                            style={{
                              height: "25%",
                              top: "50%",
                              transform: "translateY(-50%)",
                            }}
                            aria-hidden
                          />
                        </div>
                      </div>
                      <div className="pt-1 pb-1 text-center sm:pt-2">
                        <p className="font-label mb-2 text-xs uppercase tracking-widest text-on-surface-variant">
                          Quét tại cổng vào
                        </p>
                        <p className="font-headline text-lg font-bold tracking-widest text-on-surface sm:text-xl">
                          {result.checkInCode}
                        </p>
                      </div>
                    </>
                  ) : (
                    <div className="flex min-h-[200px] flex-col items-center justify-center gap-2 p-8 text-center text-sm text-on-surface-variant">
                      <span
                        className="inline-block h-10 w-10 animate-spin rounded-sm border-2 border-secondary border-t-transparent"
                        aria-hidden
                      />
                      Đang tải mã check-in…
                    </div>
                  )}
                </div>
              </div>
            </div>
          </div>
        )}
      </div>

      <AuthModal open={isAuthModalOpen} onOpenChange={setIsAuthModalOpen} />
    </main>
  );
}

export default PaymentResult;
