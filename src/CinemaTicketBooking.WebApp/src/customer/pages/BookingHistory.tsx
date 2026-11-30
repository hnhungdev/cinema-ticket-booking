import { useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { useCustomerBookingHistory } from "../hooks";
import { useAuthStore } from "../../shared/stores/auth-store";
import {
  formatCurrency,
  formatDateTime,
} from "../../shared/helpers/formatHelper";
import { normalizeBookingStatus } from "../types/Booking";
import { getApiErrorMessage } from "../../shared/apis/apiError";

const PAGE_SIZE = 5;

function BookingHistory() {
  const user = useAuthStore((state) => state.user);
  const [pageNumber, setPageNumber] = useState(1);

  const {
    data: historyData,
    isLoading: isHistoryLoading,
    isError: isHistoryError,
    error: historyQueryError,
  } = useCustomerBookingHistory(pageNumber, PAGE_SIZE, undefined, Boolean(user));

  const items = historyData?.items ?? [];
  const totalPages = Math.max(1, historyData?.totalPages ?? 1);
  const totalItems = historyData?.totalItems ?? 0;
  const loading = isHistoryLoading && items.length === 0;

  const errorText = isHistoryError
    ? getApiErrorMessage(historyQueryError, "Không tải được lịch sử đặt vé.")
    : null;

  const pageInfoLabel = useMemo(
    () => `Trang ${pageNumber}/${Math.max(1, totalPages)}`,
    [pageNumber, totalPages],
  );

  if (!user) {
    return (
      <main className="mx-auto min-h-[60vh] w-full max-w-screen-xl px-8 pb-12 pt-28">
        <div className="rounded-2xl border border-outline-variant/20 bg-surface-container-low p-8 text-center">
          <h1 className="font-headline text-3xl font-bold">Lịch sử đặt vé</h1>
          <p className="mt-3 text-on-surface-variant">
            Bạn cần đăng nhập để xem lịch sử đặt vé cá nhân.
          </p>
          <Link
            to="/"
            className="mt-6 inline-flex items-center justify-center rounded-full bg-gradient-to-r from-primary to-primary-container px-6 py-3 text-sm font-bold text-on-primary"
          >
            Quay lại trang chủ
          </Link>
        </div>
      </main>
    );
  }

  return (
    <main className="mx-auto w-full max-w-screen-xl px-8 pb-14 pt-28">
      <section className="mb-8 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="font-headline text-4xl font-bold tracking-tight">
            Lịch sử đặt vé
          </h1>
          <p className="mt-2 text-on-surface-variant">
            Xin chào {user.fullName ?? "bạn"}, dưới đây là các giao dịch gần
            nhất của bạn.
          </p>
        </div>
        <span className="rounded-full border border-outline-variant/30 px-4 py-2 text-xs uppercase tracking-widest text-on-surface-variant">
          Tổng {totalItems} đơn
        </span>
      </section>

      {errorText && (
        <div className="mb-6 rounded-xl border border-red-400/30 bg-red-500/10 px-4 py-3 text-sm text-red-200">
          {errorText}
        </div>
      )}

      {loading ? (
        <div className="flex min-h-[240px] items-center justify-center">
          <span
            className="inline-block h-10 w-10 animate-spin rounded-full border-2 border-secondary border-t-transparent"
            aria-hidden
          />
        </div>
      ) : items.length === 0 ? (
        <div className="rounded-2xl border border-outline-variant/20 bg-surface-container-low p-8 text-center text-on-surface-variant">
          Bạn chưa có đơn đặt vé nào.
        </div>
      ) : (
        <div className="space-y-4">
          {items.map((booking) => {
            const status = normalizeBookingStatus(booking.status);
            return (
              <article
                key={booking.bookingId}
                className="rounded-2xl border border-outline-variant/20 bg-surface-container-low p-5 shadow-[0_8px_30px_rgba(0,0,0,0.2)]"
              >
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <p className="text-xs uppercase tracking-wider text-on-surface-variant">
                      Mã đơn
                    </p>
                    <p className="font-mono text-sm">
                      {booking.bookingCode || booking.bookingId}
                    </p>
                  </div>
                  <span
                    className={`rounded-full border px-3 py-1 text-xs font-semibold ${status.className}`}
                  >
                    {status.label}
                  </span>
                </div>
                <div className="mt-4 grid gap-3 text-sm md:grid-cols-2">
                  <div>
                    <p className="text-on-surface-variant">Phim</p>
                    <p className="font-semibold">{booking.movieName}</p>
                  </div>
                  <div>
                    <p className="text-on-surface-variant">Phòng chiếu</p>
                    <p className="font-semibold">{booking.screenCode}</p>
                  </div>
                  <div>
                    <p className="text-on-surface-variant">Suất chiếu</p>
                    <p className="font-semibold">
                      {formatDateTime(booking.showTimeStartAt)}
                    </p>
                  </div>
                  <div>
                    <p className="text-on-surface-variant">Thành tiền</p>
                    <p className="font-semibold text-secondary">
                      {formatCurrency(booking.totalAmount)}
                    </p>
                  </div>
                </div>
                <p className="mt-4 text-xs text-on-surface-variant">
                  Đặt lúc: {formatDateTime(booking.createdAt)}
                </p>
              </article>
            );
          })}
        </div>
      )}

      <section className="mt-8 flex items-center justify-end gap-3">
        <button
          type="button"
          onClick={() => setPageNumber((prev) => Math.max(1, prev - 1))}
          disabled={loading || pageNumber <= 1}
          className="rounded-full border border-outline-variant/30 px-4 py-2 text-sm text-on-surface disabled:cursor-not-allowed disabled:opacity-50"
        >
          Trang trước
        </button>
        <span className="text-sm text-on-surface-variant">{pageInfoLabel}</span>
        <button
          type="button"
          onClick={() =>
            setPageNumber((prev) => Math.min(totalPages, prev + 1))
          }
          disabled={loading || pageNumber >= totalPages}
          className="rounded-full border border-outline-variant/30 px-4 py-2 text-sm text-on-surface disabled:cursor-not-allowed disabled:opacity-50"
        >
          Trang sau
        </button>
      </section>
    </main>
  );
}

export default BookingHistory;
