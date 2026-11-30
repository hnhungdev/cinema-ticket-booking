import { useMemo, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import {
  useCustomerBookingById,
  useAvailablePaymentGateways,
  useRetryPaymentMutation,
  useCancelBookingMutation,
} from "../hooks";
import {
  isRedirectBehavior,
} from "../types/Payment";

import { useToast } from "../../shared/contexts/ToastContext";
import { formatCurrency, formatDateTime } from "../../shared/helpers/formatHelper";
import { useAuthStore } from "../../shared/stores/auth-store";
import { getApiErrorMessage } from "../../shared/apis/apiError";

function resolvePaymentIcon(icon: string | null | undefined): string | null {
  if (!icon || !icon.trim()) {
    return null;
  }
  const trimmed = icon.trim();
  if (trimmed.startsWith("<svg") || trimmed.includes("xmlns=")) {
    return `data:image/svg+xml;utf8,${encodeURIComponent(trimmed)}`;
  }
  return trimmed;
}

export default function RetryPayment() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { success } = useToast();

  const bookingId = searchParams.get("bookingId");
  const userId = useAuthStore((state) => state.user?.id);

  const {
    data: booking,
    isLoading: bookingLoading,
    isError: bookingError,
  } = useCustomerBookingById(bookingId);

  const {
    data: gateways = [],
    isLoading: gatewaysLoading,
    isError: gatewaysError,
  } = useAvailablePaymentGateways();

  const retryPaymentMutation = useRetryPaymentMutation();
  const cancelBookingMutation = useCancelBookingMutation();

  const [selectedPaymentMethod, setSelectedPaymentMethod] = useState<
    string | null
  >(null);

  const resolvedPaymentMethod =
    selectedPaymentMethod ?? (gateways[0]?.method ?? null);

  const loading = (bookingLoading || gatewaysLoading) && !booking;

  const loadError = useMemo(() => {
    if (!bookingId) return "Thiếu mã đặt vé.";
    if (bookingError || gatewaysError)
      return "Không thể lấy thông tin đặt vé hoặc các phương thức thanh toán.";
    if (booking && (booking.status !== "Pending" || !booking.canRetryPayment))
      return "Đặt vé đã hết lượt hoặc thời gian thanh toán lại.";
    return null;
  }, [bookingId, bookingError, gatewaysError, booking]);

  const [submitError, setSubmitError] = useState<string | null>(null);
  const submitting = retryPaymentMutation.isPending;
  const cancellingBooking = cancelBookingMutation.isPending;

  // Xử lý sự kiện nhấn "Thanh toán lại"
  const onRetryPaymentClick = async (
    overrideMethod?: string | React.MouseEvent,
  ) => {
    const method =
      (typeof overrideMethod === "string" ? overrideMethod : undefined) ||
      resolvedPaymentMethod;
    if (!bookingId || !method) return;

    setSubmitError(null);

    try {
      const res = await retryPaymentMutation.mutateAsync({
        bookingId,
        body: {
          customerId: userId || "",
          paymentMethod: method,
          ipAddress: "127.0.0.1",
        },
      });

      const behavior = isRedirectBehavior(res.redirectBehavior);
      if (behavior === "Redirect" && res.paymentUrl) {
        window.location.assign(res.paymentUrl);
        return;
      }

      if (res.paymentUrl) {
        window.location.assign(res.paymentUrl);
      } else {
        setSubmitError("Không nhận được liên kết thanh toán từ hệ thống.");
      }
    } catch (error) {
      setSubmitError(
        getApiErrorMessage(
          error,
          "Không thể xử lý thanh toán. Vui lòng thử lại.",
        ),
      );
    }
  };

  // Xử lý Hủy vé
  const onCancelBookingClick = async () => {
    if (!bookingId) return;

    setSubmitError(null);
    try {
      await cancelBookingMutation.mutateAsync(bookingId);
      success("Hủy đặt vé thành công!");
      setTimeout(() => {
        navigate("/showtimes");
      }, 1000);
    } catch (error) {
      setSubmitError(getApiErrorMessage(error, "Không thể hủy đặt vé."));
    }
  };

  if (loadError) {
    return (
      <main className="mx-auto w-full max-w-screen-lg px-8 pb-12 pt-28">
        <div className="rounded-xl border border-red-500/30 bg-red-500/10 p-6 text-red-300">
          <p className="font-semibold">{loadError}</p>
        </div>
        <Link
          to="/showtimes"
          className="mt-4 inline-block text-secondary hover:underline"
        >
          Lịch chiếu
        </Link>
      </main>
    );
  }

  if (loading || !booking) {
    return (
      <main className="mx-auto flex min-h-[50vh] w-full max-w-screen-lg items-center justify-center px-8 pt-28">
        <div className="flex flex-col items-center gap-3 text-on-surface-variant">
          <span
            className="inline-block h-10 w-10 animate-spin rounded-full border-2 border-secondary border-t-transparent"
            aria-hidden
          />
          <p>Đang tải thông tin thanh toán…</p>
        </div>
      </main>
    );
  }

  return (
    <main className="mx-auto grid w-full max-w-screen-lg grid-cols-1 gap-8 px-8 pb-12 pt-24 md:pt-28 lg:grid-cols-2">
      {/* Cột trái: Tóm tắt thông tin vé */}
      <section className="flex flex-col gap-6">
        <div>
          <h1 className="mb-2 font-headline text-3xl font-bold tracking-tight md:text-4xl">
            Thử lại thanh toán
          </h1>
          <p className="text-on-surface-variant">
            Thanh toán trước đó không thành công. Hãy chọn phương thức và thử
            lại.
          </p>
        </div>

        <div className="rounded-xl border border-outline-variant/10 bg-surface-container-low p-6">
          <h2 className="mb-4 text-xl font-semibold">Tóm tắt vé</h2>
          <div className="flex flex-col gap-3 text-sm">
            <div className="flex justify-between">
              <span className="text-on-surface-variant">Phim:</span>
              <span className="text-right font-semibold text-on-surface">
                {booking.movieName}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-on-surface-variant">Phòng chiếu:</span>
              <span className="font-medium text-on-surface">
                {booking.screenCode}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-on-surface-variant">Suất chiếu:</span>
              <span className="font-medium text-on-surface">
                {formatDateTime(booking.showTimeStartAt)}
              </span>
            </div>
            <div className="flex justify-between">
              <span className="text-on-surface-variant">Ghế:</span>
              <span className="max-w-[200px] break-words font-medium text-right text-on-surface">
                {booking.tickets.map((t) => t.seatCode).join(", ")}
              </span>
            </div>
            {booking.concessions.length > 0 && (
              <div className="mt-2 flex justify-between border-t border-outline-variant/10 pt-2">
                <span className="text-on-surface-variant">Bắp nước:</span>
                <span className="max-w-[200px] break-words font-medium text-right text-on-surface">
                  {booking.concessions
                    .map((c) => `${c.quantity}x ${c.name}`)
                    .join(", ")}
                </span>
              </div>
            )}
            <div className="mt-4 flex justify-between border-t border-outline-variant/20 pt-4 text-lg font-bold">
              <span>Tổng tiền:</span>
              <span className="text-secondary">
                {formatCurrency(booking.totalAmount)}
              </span>
            </div>
          </div>
        </div>
      </section>

      {/* Cột phải: Phương thức thanh toán & Nút hành động */}
      <section className="flex flex-col gap-6">
        <div className="rounded-xl border border-outline-variant/10 bg-surface-container-low p-6">
          <h2 className="mb-4 flex items-center gap-2 font-headline text-xl font-semibold">
            <span className="material-symbols-outlined text-secondary">
              payment
            </span>
            Phương thức thanh toán
          </h2>

          {submitError && (
            <div className="mb-4 rounded-lg bg-red-500/10 p-3 text-sm text-red-400">
              {submitError}
            </div>
          )}

          {gateways.length === 0 ? (
            <p className="text-sm text-amber-200/80">
              Chưa cấu hình phương thức thanh toán.
            </p>
          ) : (
            <div className="flex flex-col gap-3">
              {gateways.map((g) => {
                const selected = resolvedPaymentMethod === g.method;
                const iconDataUrl = resolvePaymentIcon(g.icon);
                return (
                  <button
                    key={g.method}
                    type="button"
                    onClick={() => setSelectedPaymentMethod(g.method)}
                    className={`flex h-16 items-center gap-4 rounded-xl border px-4 transition-all ${
                      selected
                        ? "border-secondary bg-secondary/5 shadow-[0_0_15px_rgba(0,244,254,0.15)]"
                        : "border-outline-variant/10 bg-surface-container-highest hover:border-outline-variant/30 hover:bg-surface-container-highest/80"
                    }`}
                  >
                    <div className="flex h-10 w-10 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-white p-1">
                      {iconDataUrl ? (
                        <img
                          src={iconDataUrl}
                          alt={g.displayName || g.method}
                          className="max-h-full max-w-full object-contain"
                        />
                      ) : (
                        <span className="material-symbols-outlined text-gray-400">
                          account_balance_wallet
                        </span>
                      )}
                    </div>
                    <span className="font-semibold text-on-surface">
                      {g.displayName || g.method}
                    </span>
                  </button>
                );
              })}
            </div>
          )}

          <button
            type="button"
            disabled={
              submitting || !resolvedPaymentMethod || gateways.length === 0
            }
            onClick={onRetryPaymentClick}
            className="mt-6 flex w-full items-center justify-center gap-2 rounded-xl bg-secondary py-4 font-bold text-on-secondary transition-all hover:bg-secondary/90 hover:shadow-[0_0_20px_rgba(0,244,254,0.3)] active:scale-[0.99] disabled:opacity-50"
          >
            {submitting ? (
              <>
                <span className="material-symbols-outlined animate-spin">
                  progress_activity
                </span>
                <span>Đang xử lý…</span>
              </>
            ) : (
              <>
                <span className="material-symbols-outlined">
                  shopping_cart_checkout
                </span>
                Thanh toán lại {formatCurrency(booking.totalAmount)}
              </>
            )}
          </button>

          <button
            type="button"
            disabled={submitting || cancellingBooking}
            onClick={onCancelBookingClick}
            className="mt-3 flex w-full items-center justify-center gap-2 rounded-xl border border-outline-variant/30 bg-transparent py-4 font-bold text-on-surface-variant transition-all hover:bg-surface-container-highest hover:text-on-surface disabled:opacity-50"
          >
            {cancellingBooking ? (
              <>
                <span className="material-symbols-outlined animate-spin">
                  progress_activity
                </span>
                <span>Đang hủy…</span>
              </>
            ) : (
              <>
                <span className="material-symbols-outlined">cancel</span>
                Hủy đặt vé
              </>
            )}
          </button>
        </div>
      </section>
    </main>
  );
}
