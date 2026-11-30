import { useCallback, useMemo, useState } from "react";
import { Link, useLocation, useSearchParams } from "react-router-dom";
import {
  useCustomerShowtimeDetail,
  useCustomerConcessions,
  useAvailablePaymentGateways,
  useCreateBookingMutation,
} from "../hooks";
import { clearCheckoutDraft, loadCheckoutDraft } from "../lib/checkoutDraft";
import type { ShowTimeSeatDto } from "../types/ShowTime";
import type { ConcessionDto } from "../types/Concession";
import { isRedirectBehavior } from "../types/Payment";
import { useAuthStore } from "../../shared/stores/auth-store";
import { useToast } from "../../shared/contexts/ToastContext";
import { formatCurrency, formatDateTime } from "../../shared/helpers/formatHelper";
import { getApiErrorMessage } from "../../shared/apis/apiError";

type CheckoutLocationState = {
  showtimeId?: string;
  selectedSeatIds?: string[];
};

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

export default function Checkout() {
  const [searchParams] = useSearchParams();
  const location = useLocation();
  const { error: toastError } = useToast();

  const showtimeId = searchParams.get("showtimeId");
  const locState = location.state as CheckoutLocationState | null;

  const user = useAuthStore((state) => state.user);

  const [customerName, setCustomerName] = useState(() => user?.fullName ?? "");
  const [customerEmail, setCustomerEmail] = useState(() => user?.email ?? "");
  const [customerPhone, setCustomerPhone] = useState(
    () => user?.phoneNumber ?? "",
  );

  const [prevUser, setPrevUser] = useState(user);

  if (user !== prevUser) {
    setPrevUser(user);
    if (user) {
      if (!customerName && user.fullName) setCustomerName(user.fullName);
      if (!customerEmail && user.email) setCustomerEmail(user.email);
      if (!customerPhone && user.phoneNumber)
        setCustomerPhone(user.phoneNumber);
    }
  }

  const {
    data: showtime,
    isLoading: showtimeLoading,
    isError: showtimeError,
  } = useCustomerShowtimeDetail(showtimeId);

  const {
    data: rawConcessions = [],
    isLoading: concessionsLoading,
  } = useCustomerConcessions();

  const concessions = useMemo(
    () => rawConcessions.filter((c) => c.isActive),
    [rawConcessions],
  );

  const {
    data: gateways = [],
    isLoading: gatewaysLoading,
  } = useAvailablePaymentGateways();

  const createBookingMutation = useCreateBookingMutation();

  const [selectedSeatIds] = useState<string[]>(() => {
    if (!showtimeId) return [];
    const fromState = locState?.selectedSeatIds;
    if (fromState && fromState.length > 0) return fromState;
    const fromStore = loadCheckoutDraft(showtimeId);
    return fromStore?.selectedSeatIds ?? [];
  });

  const [concessionQty, setConcessionQty] = useState<Record<string, number>>(
    {},
  );

  const [selectedPaymentMethod, setSelectedPaymentMethod] = useState<
    string | null
  >(null);

  const resolvedPaymentMethod =
    selectedPaymentMethod ?? (gateways[0]?.method ?? null);

  const loadError = useMemo(() => {
    if (!showtimeId) return "Thiếu mã suất chiếu.";
    if (selectedSeatIds.length === 0)
      return "Không tìm thấy ghế đã chọn. Vui lòng chọn lại.";
    if (showtimeError)
      return "Không tải được dữ liệu thanh toán. Vui lòng thử lại.";
    return null;
  }, [showtimeId, selectedSeatIds.length, showtimeError]);

  const loading =
    (showtimeLoading || concessionsLoading || gatewaysLoading) && !showtime;

  const [submitError, setSubmitError] = useState<string | null>(null);
  const submitting = createBookingMutation.isPending;

  const backToSeatSelectionPath = showtimeId
    ? `/showtimes/${showtimeId}/seats`
    : "/showtimes";

  const selectedSeats: ShowTimeSeatDto[] = useMemo(() => {
    if (!showtime) {
      return [];
    }
    const set = new Set(selectedSeatIds);
    return showtime.seats.filter((s) => set.has(s.id));
  }, [showtime, selectedSeatIds]);

  const seatsSubtotal = useMemo(
    () => selectedSeats.reduce((s, t) => s + t.price, 0),
    [selectedSeats],
  );

  const concessionLines = useMemo(() => {
    return concessions
      .map((c) => {
        const q = concessionQty[c.id] ?? 0;
        if (q <= 0) {
          return null;
        }
        return { concession: c, quantity: q, lineTotal: c.price * q };
      })
      .filter(
        (
          x,
        ): x is {
          concession: ConcessionDto;
          quantity: number;
          lineTotal: number;
        } => x != null,
      );
  }, [concessions, concessionQty]);

  const concessionSubtotal = useMemo(
    () => concessionLines.reduce((s, l) => s + l.lineTotal, 0),
    [concessionLines],
  );

  const totalAmount = seatsSubtotal + concessionSubtotal;

  const setQty = useCallback((concessionId: string, next: number) => {
    setConcessionQty((prev) => {
      const p = { ...prev };
      if (next <= 0) {
        delete p[concessionId];
      } else {
        p[concessionId] = next;
      }
      return p;
    });
  }, []);

  const onSubmitPayment = async () => {
    if (!showtimeId || !showtime || selectedSeatIds.length === 0) {
      return;
    }
    if (
      !customerName.trim() ||
      !customerEmail.trim() 
    ) {
      const msg = "Vui lòng nhập đủ họ tên, email và số điện thoại.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }
    if (!resolvedPaymentMethod) {
      const msg = "Chưa chọn phương thức thanh toán.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }

    setSubmitError(null);

    try {
      const res = await createBookingMutation.mutateAsync({
        showTimeId: showtimeId,
        customerId: user!.id,
        customerName: customerName.trim(),
        customerEmail: customerEmail.trim(),
        customerPhoneNumber: customerPhone.trim(),
        selectedSeatIds: selectedSeatIds,
        concessions: concessionLines.map((l) => ({
          concessionId: l.concession.id,
          quantity: l.quantity,
        })),
        paymentMethod: resolvedPaymentMethod,
        ipAddress: "127.0.0.1",
      });

      if (showtimeId) {
        clearCheckoutDraft(showtimeId);
      }

      const behavior = isRedirectBehavior(res.redirectBehavior);
      if (
        (behavior === "Redirect" || !res.redirectBehavior) &&
        res.paymentUrl
      ) {
        window.location.assign(res.paymentUrl);
        return;
      }

      if (!res.paymentUrl) {
        const msg =
          "Hệ thống không nhận được liên kết thanh toán. Vui lòng thử lại.";
        setSubmitError(msg);
        toastError(msg);
      }
    } catch (error) {
      const message = getApiErrorMessage(
        error,
        "Không thể xử lý thanh toán. Vui lòng thử lại.",
      );
      setSubmitError(message);
      toastError(message);
    }
  };

  if (!showtimeId) {
    return (
      <main className="mx-auto w-full max-w-screen-lg px-8 pb-12 pt-28">
        <p className="text-on-surface-variant">Thiếu mã suất chiếu.</p>
        <Link
          to="/showtimes"
          className="mt-4 inline-block text-secondary hover:underline"
        >
          Lịch chiếu
        </Link>
      </main>
    );
  }

  if (loadError) {
    return (
      <main className="mx-auto w-full max-w-screen-lg px-8 pb-12 pt-28">
        <p className="text-on-surface-variant">{loadError}</p>
        <Link
          to={backToSeatSelectionPath}
          className="mt-4 inline-block text-secondary hover:underline"
        >
          Quay lại đặt ghế
        </Link>
      </main>
    );
  }

  if (loading || !showtime) {
    return (
      <main className="mx-auto flex min-h-[50vh] w-full max-w-screen-lg items-center justify-center px-8 pt-28">
        <div className="flex flex-col items-center gap-3 text-on-surface-variant">
          <span
            className="inline-block h-10 w-10 animate-spin rounded-full border-2 border-secondary border-t-transparent"
            aria-hidden
          />
          <p>Đang tải thanh toán…</p>
        </div>
      </main>
    );
  }

  if (selectedSeatIds.length === 0) {
    return (
      <main className="mx-auto w-full max-w-screen-lg px-8 pb-12 pt-28">
        <p className="text-on-surface-variant">
          Không còn ghế hợp lệ. Vui lòng chọn lại.
        </p>
        <Link
          to={backToSeatSelectionPath}
          className="mt-4 inline-block text-secondary hover:underline"
        >
          Quay lại đặt ghế
        </Link>
      </main>
    );
  }

  const seatList = selectedSeats.map((t) => t.code).join(", ");

  return (
    <main className="mx-auto grid w-full max-w-screen-2xl grid-cols-1 gap-8 px-8 pb-12 pt-24 md:pt-28 lg:grid-cols-12 lg:gap-12">
      <section className="flex flex-col gap-10 lg:col-span-8">
        <div>
          <Link
            to={backToSeatSelectionPath}
            className="group mb-4 flex items-center text-sm text-on-surface-variant transition-colors hover:text-secondary"
          >
            <span className="material-symbols-outlined mr-1 text-lg transition-transform group-hover:-translate-x-1">
              arrow_back
            </span>
            Quay lại đặt ghế
          </Link>
          <h1 className="mb-2 font-headline text-4xl font-bold tracking-tight md:text-5xl">
            Thanh toán
          </h1>
          <p className="text-on-surface-variant">
            Hoàn tất đặt vé để có trải nghiệm điện ảnh khó quên.
          </p>
        </div>

        <section className="rounded-xl border border-outline-variant/10 bg-surface-container-low p-6 md:p-8">
          <h2 className="mb-4 font-headline text-xl font-semibold">
            Thông tin liên hệ
          </h2>
          <div className="grid gap-4 sm:grid-cols-1">
            <label className="block text-sm text-on-surface-variant">
              Họ tên
              <input
                value={customerName}
                onChange={(e) => setCustomerName(e.target.value)}
                className="mt-1 w-full rounded-lg border border-outline-variant/30 bg-surface-container-highest px-3 py-2 text-on-background"
                autoComplete="name"
                placeholder="Nguyễn Văn A"
              />
            </label>
            <label className="block text-sm text-on-surface-variant">
              Email
              <input
                value={customerEmail}
                onChange={(e) => setCustomerEmail(e.target.value)}
                className="mt-1 w-full rounded-lg border border-outline-variant/30 bg-surface-container-highest px-3 py-2 text-on-background"
                autoComplete="email"
                type="email"
                placeholder="you@example.com"
              />
            </label>
            <label className="block text-sm text-on-surface-variant">
              Số điện thoại
              <input
                value={customerPhone}
                onChange={(e) => setCustomerPhone(e.target.value)}
                className="mt-1 w-full rounded-lg border border-outline-variant/30 bg-surface-container-highest px-3 py-2 text-on-background"
                autoComplete="tel"
                inputMode="tel"
                placeholder="09xxxxxxxx"
              />
            </label>
          </div>
        </section>

        <section className="rounded-xl bg-surface-container-low p-6 md:p-8">
          <h2 className="mb-6 flex items-center gap-3 font-headline text-2xl font-semibold">
            <span className="material-symbols-outlined text-secondary">
              fastfood
            </span>
            Đồ ăn &amp; Nước uống
          </h2>
          {concessions.length === 0 ? (
            <p className="text-sm text-on-surface-variant">
              Hiện không có sản phẩm nào.
            </p>
          ) : (
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              {concessions.map((item) => {
                const q = concessionQty[item.id] ?? 0;
                return (
                  <div
                    key={item.id}
                    className="flex flex-col gap-3 rounded-lg border border-outline-variant/20 bg-surface-container-highest p-4 sm:flex-row"
                  >
                    <div className="h-24 w-full shrink-0 overflow-hidden rounded-md bg-surface-dim sm:h-20 sm:w-20">
                      {item.imageUrl ? (
                        <img
                          src={item.imageUrl}
                          alt=""
                          className="h-full w-full object-cover"
                        />
                      ) : null}
                    </div>
                    <div className="min-w-0 flex-1">
                      <h3 className="font-headline text-lg font-medium">
                        {item.name}
                      </h3>
                      <p className="mb-3 text-sm font-bold text-secondary">
                        {formatCurrency(item.price)}
                      </p>
                      <div className="flex items-center gap-2">
                        <button
                          type="button"
                          disabled={q <= 0}
                          onClick={() => setQty(item.id, q - 1)}
                          className="rounded border border-outline-variant/30 px-2.5 py-1 text-sm font-bold text-on-surface disabled:opacity-30"
                        >
                          −
                        </button>
                        <span className="min-w-[2ch] text-center text-sm font-semibold">
                          {q}
                        </span>
                        <button
                          type="button"
                          onClick={() => setQty(item.id, q + 1)}
                          className="rounded border border-secondary/40 bg-secondary/10 px-2.5 py-1 text-sm font-bold text-secondary"
                        >
                          +
                        </button>
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </section>

        <section className="rounded-xl bg-surface-container-low p-6 md:p-8">
          <h2 className="mb-2 flex items-center gap-3 font-headline text-2xl font-semibold">
            <span className="material-symbols-outlined text-secondary">
              payment
            </span>
            Phương thức thanh toán
          </h2>
          {gateways.length === 0 ? (
            <p className="text-sm text-amber-200/80">
              Chưa cấu hình phương thức thanh toán.
            </p>
          ) : (
            <div className="mb-2 grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-3">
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
                          className="h-full w-full object-contain"
                        />
                      ) : (
                        <span className="material-symbols-outlined text-xl text-secondary">
                          account_balance
                        </span>
                      )}
                    </div>
                    <div className="min-w-0 flex-1 overflow-hidden">
                      <h3 className="truncate font-headline text-sm font-semibold">
                        {g.displayName || g.method}
                      </h3>
                      <p className="truncate text-[9px] uppercase tracking-wider text-on-surface-variant/70">
                        {g.method}
                      </p>
                    </div>
                  </button>
                );
              })}
            </div>
          )}
        </section>
      </section>

      <aside className="lg:col-span-4">
        <div className="rounded-sm border border-outline-variant/10 bg-surface-container-highest p-6 shadow-[0_20px_40px_rgba(0,0,0,0.4)] lg:sticky lg:top-28">
          <h3 className="mb-1 font-headline text-2xl font-bold">
            {showtime.movieName}
          </h3>
          <p className="mb-1 text-sm text-on-surface-variant">
            {formatDateTime(showtime.startAt)} · {showtime.screenCode}
          </p>
          <p className="mb-1 text-sm text-on-surface-variant">
            {showtime.cinemaName}
          </p>
          <div className="mb-6 text-sm">
            <p>
              Ghế: <span className="font-bold text-secondary">{seatList}</span>
            </p>
            <p className="text-on-surface-variant">
              {selectedSeatIds.length} vé
            </p>
          </div>
          <div className="space-y-2 border-t border-outline-variant/20 pt-4 text-sm">
            <div className="flex justify-between">
              <span className="text-on-surface-variant">Vé</span>
              <span>{formatCurrency(seatsSubtotal)}</span>
            </div>
            {concessionLines.map((l) => (
              <div key={l.concession.id} className="flex justify-between">
                <span className="text-on-surface-variant">
                  {l.concession.name} (×{l.quantity})
                </span>
                <span>{formatCurrency(l.lineTotal)}</span>
              </div>
            ))}
          </div>

          {submitError && (
            <div className="mt-4 rounded border border-red-400/30 bg-red-500/10 px-3 py-2 text-sm text-red-200">
              {submitError}
            </div>
          )}
          <div className="mt-6 flex items-end justify-between border-t border-outline-variant/20 pt-4">
            <span className="font-headline text-lg text-on-surface-variant">
              Tổng cộng
            </span>
            <span className="font-headline text-3xl font-bold text-secondary">
              {formatCurrency(totalAmount)}
            </span>
          </div>
          <button
            type="button"
            disabled={
              submitting || gateways.length === 0 || !resolvedPaymentMethod
            }
            onClick={() => {
              void onSubmitPayment();
            }}
            className="mt-6 flex w-full items-center justify-center gap-2 bg-gradient-to-br from-primary to-primary-container py-4 font-headline font-bold text-on-primary transition-all hover:shadow-[0_0_20px_rgba(0,244,254,0.6)] active:scale-[0.99] disabled:cursor-not-allowed disabled:opacity-50"
          >
            {submitting ? (
              <span
                className="inline-block h-5 w-5 shrink-0 animate-spin rounded-full border-2 border-on-primary border-t-transparent"
                aria-hidden
              />
            ) : (
              <span className="material-symbols-outlined">lock</span>
            )}
            Thanh toán {formatCurrency(totalAmount)}
          </button>
        </div>
      </aside>
    </main>
  );
}
