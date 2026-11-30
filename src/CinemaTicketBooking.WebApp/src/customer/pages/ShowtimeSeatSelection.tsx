import type { HubConnection } from "@microsoft/signalr";
import { useEffect, useMemo, useRef, useState } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";
import { connectTicketStatusHub } from "../apis/ticketRealtime";
import {
  lockShowTimeSeat,
  releaseShowTimeSeat,
  validateSeatSelection,
} from "../apis/showtimeApi";
import { useCustomerShowtimeDetail } from "../hooks";
import { saveCheckoutDraft } from "../lib/checkoutDraft";
import { useToast } from "../../shared/contexts/ToastContext";
import type { ApiSeatStatus, ShowTimeDetailDto } from "../types/ShowTime";
import { useAuthStore } from "../../shared/stores/auth-store";
import AuthModal from "../components/AuthModal";
import { formatCurrency, formatDateTime } from "../../shared/helpers/formatHelper";
import { getApiErrorMessage } from "../../shared/apis/apiError";

function ShowtimeSeatSelection() {
  const { showtimeId } = useParams<{ showtimeId: string }>();
  const [searchParams] = useSearchParams();
  const returnUrl = searchParams.get("returnUrl") || "/showtimes";

  const {
    data: initialShowtime,
    isLoading: isShowtimeLoading,
    isFetching: isShowtimeFetching,
    isError: isShowtimeError,
  } = useCustomerShowtimeDetail(showtimeId, {
    refetchOnMount: "always",
  });

  const [showtime, setShowtime] = useState<ShowTimeDetailDto | null>(null);
  const [seats, setSeats] = useState<ShowTimeDetailDto["seats"]>([]);
  const [selectedSeatCodes, setSelectedSeatCodes] = useState<string[]>([]);
  const [pendingSeatCodes, setPendingSeatCodes] = useState<string[]>([]);
  const [actionError, setActionError] = useState<string | null>(null);
  const [checkoutNavigating, setCheckoutNavigating] = useState(false);
  const [isAuthModalOpen, setIsAuthModalOpen] = useState(false);

  const currentUserId = useAuthStore((state) => state.user?.id);

  const navigate = useNavigate();
  const { warning } = useToast();

  const seatRequestLockRef = useRef<string | null>(null);

  useEffect(() => {
    if (initialShowtime) {
      setShowtime(initialShowtime);
      setSeats(initialShowtime.seats);
      setSelectedSeatCodes(
        initialShowtime.seats
          .filter(
            (s) =>
              s.status === "Locked" &&
              s.bookingId == null &&
              s.lockedBy != null &&
              s.lockedBy === currentUserId,
          )
          .map((s) => s.code),
      );
    }
  }, [initialShowtime, currentUserId]);

  const loading =
    isShowtimeFetching ||
    (isShowtimeLoading && !showtime) ||
    (!isShowtimeError && (!showtime || showtime !== initialShowtime));
  const error = isShowtimeError
    ? "Không tải được chi tiết suất chiếu."
    : null;

  useEffect(() => {
    if (!showtimeId) {
      return;
    }
    const targetShowtimeId = showtimeId;
    let connection: HubConnection | null = null;
    let disposed = false;

    async function connect() {
      try {
        connection = await connectTicketStatusHub(targetShowtimeId, (event) => {
          setSeats((currentSeats) =>
            currentSeats.map((seat) => {
              if (seat.id !== event.seatId && seat.code !== event.seatCode) {
                return seat;
              }
              const nextLockedBy =
                event.status === "Locked" ? (event.lockedBy ?? null) : null;
              return {
                ...seat,
                status: (typeof event.status === "string"
                  ? event.status
                  : seat.status) as ApiSeatStatus,
                lockedBy: nextLockedBy,
                bookingId: event.bookingId ?? null,
              };
            }),
          );

          if (
            event.status === "Sold" ||
            event.status === "Disabled" ||
            event.status === "Available" ||
            event.bookingId != null ||
            (event.status === "Locked" &&
              event.lockedBy != null &&
              event.lockedBy !== currentUserId)
          ) {
            setSelectedSeatCodes((current) =>
              current.filter((code) => code !== event.seatCode),
            );
          }

          setPendingSeatCodes((current) =>
            current.filter((code) => code !== event.seatCode),
          );
        });
      } catch {
        if (!disposed) {
          setActionError("Không kết nối được realtime trạng thái ghế.");
        }
      }
    }

    void connect();

    return () => {
      disposed = true;
      if (!connection) return;

      void connection
        .invoke("UnsubscribeShowTime", targetShowtimeId)
        .catch(() => undefined);
      void connection.stop().catch(() => undefined);
    };
  }, [showtimeId, currentUserId]);

  const seatGridRows = useMemo(() => {
    if (!seats || seats.length === 0) return [];

    const rowsMap = new Map<number, typeof seats>();
    for (const seat of seats) {
      const list = rowsMap.get(seat.row);
      if (list) {
        list.push(seat);
      } else {
        rowsMap.set(seat.row, [seat]);
      }
    }

    return Array.from(rowsMap.values());
  }, [seats]);

  const seatsByCode = useMemo(() => {
    if (!seats) return {};
    return seats.reduce<Record<string, ShowTimeDetailDto["seats"][number]>>(
      (acc, seat) => {
        acc[seat.code] = seat;
        return acc;
      },
      {},
    );
  }, [seats]);

  const selectedSeats = useMemo(() => {
    return selectedSeatCodes
      .map((code) => seatsByCode[code])
      .filter((seat): seat is NonNullable<typeof seat> => Boolean(seat))
      .sort((a, b) => a.code.localeCompare(b.code));
  }, [selectedSeatCodes, seatsByCode]);

  const totalAmount = useMemo(() => {
    return selectedSeats.reduce((sum, seat) => sum + (seat.price ?? 0), 0);
  }, [selectedSeats]);

  const isSeatRequestInFlight = pendingSeatCodes.length > 0;

  const toggleSeat = async (seatCode: string) => {
    if (!currentUserId) {
      setIsAuthModalOpen(true);
      return;
    }
    if (!showtime) return;

    const seat = seatsByCode[seatCode];
    if (!seat) return;

    const isSelected = selectedSeatCodes.includes(seatCode);
    const isPending = pendingSeatCodes.includes(seatCode);

    const MAX_SEATS_PER_BOOKING = 8;
    if (!isSelected && selectedSeatCodes.length >= MAX_SEATS_PER_BOOKING) {
      warning(`Bạn chỉ được chọn tối đa ${MAX_SEATS_PER_BOOKING} ghế cho mỗi lần đặt.`);
      return;
    }

    // 🟢 Kiểm tra 4 trạng thái: "Available" | "Locked" | "Sold" | "Disabled"
    const lockHeldBySomeoneElse =
      seat.status === "Locked" &&
      (seat.lockedBy == null || seat.lockedBy !== currentUserId);

    const isUnavailable =
      seat.bookingId != null ||
      seat.status === "Sold" ||
      seat.status === "Disabled" ||
      lockHeldBySomeoneElse;

    if (isPending || (!isSelected && isUnavailable)) return;
    if (pendingSeatCodes.length > 0 && !pendingSeatCodes.includes(seatCode))
      return;

    if (seatRequestLockRef.current !== null) return;
    seatRequestLockRef.current = seatCode;

    try {
      setPendingSeatCodes((current) => [...current, seatCode]);
      setActionError(null);

      if (isSelected) {
        await releaseShowTimeSeat(showtime.id, seat.id);
        setSelectedSeatCodes((current) =>
          current.filter((code) => code !== seatCode),
        );
      } else {
        await lockShowTimeSeat(showtime.id, seat.id);
        setSelectedSeatCodes((current) => [...current, seatCode]);
      }
    } catch (error: unknown) {
      const errorMsg = getApiErrorMessage(
        error,
        "Không thể cập nhật trạng thái ghế. Vui lòng thử lại.",
      );
      warning(errorMsg);
    } finally {
      seatRequestLockRef.current = null;
      setPendingSeatCodes((current) =>
        current.filter((code) => code !== seatCode),
      );
    }
  };

  if (!showtimeId) {
    return (
      <main className="min-h-screen bg-background px-8 pb-12 pt-24 text-on-background md:pt-28">
        <div className="mx-auto w-full max-w-screen-2xl rounded-xl border border-red-400/30 bg-red-500/10 p-8 text-center text-red-200">
          Thiếu mã suất chiếu.
        </div>
      </main>
    );
  }

  if (loading) {
    return (
      <main className="min-h-screen bg-background px-8 pb-12 pt-24 text-on-background md:pt-28">
        <div className="mx-auto w-full max-w-screen-2xl rounded-xl border border-outline-variant/20 bg-surface-container-low p-8 text-center text-on-surface-variant">
          Đang tải sơ đồ ghế...
        </div>
      </main>
    );
  }

  if (error || !showtime) {
    return (
      <main className="min-h-screen bg-background px-8 pb-12 pt-24 text-on-background md:pt-28">
        <div className="mx-auto w-full max-w-screen-2xl rounded-xl border border-red-400/30 bg-red-500/10 p-8 text-center text-red-200">
          {error ?? "Không tìm thấy suất chiếu."}
        </div>
      </main>
    );
  }

  const canContinueCheckout =
    selectedSeats.length > 0 && !isSeatRequestInFlight && !checkoutNavigating;

  return (
    <main className="min-h-screen bg-background text-on-background">
      <div className="mx-auto flex w-full max-w-screen-2xl flex-col gap-0 px-8 pb-40 pt-20 md:flex-row md:items-start md:gap-8 md:pb-8 md:pt-24">
        <section className="relative min-w-0 flex-1 bg-background">
          <div className="flex w-full flex-col items-center gap-4">
            <div className="flex w-full items-center gap-4">
              <button
                type="button"
                onClick={() => navigate(returnUrl)}
                className="flex h-10 w-10 items-center justify-center rounded-full border border-outline-variant/30 bg-surface-container-low text-on-surface-variant transition-colors hover:bg-surface-container"
                title="Quay lại"
              >
                <span className="material-symbols-outlined text-[20px]">
                  arrow_back
                </span>
              </button>
              <div className="flex-1 rounded-xl border border-outline-variant/20 bg-surface-container-low/60 p-4 text-sm text-on-surface-variant">
                <p className="font-semibold text-on-background">
                  {showtime.movieName}
                </p>
                <p className="mt-1">
                  {showtime.cinemaName} • {showtime.screenCode} •{" "}
                  {formatDateTime(showtime.startAt)}
                </p>
              </div>
            </div>
          </div>

          <div className="mx-auto mt-8 flex w-max max-w-full flex-col items-stretch gap-8">
            <div className="relative flex h-12 w-full min-w-0 shrink-0 items-center justify-center overflow-hidden rounded-t-[50%] border-t-4 border-secondary bg-gradient-to-t from-transparent to-surface-container-high/50 shadow-[0_-15px_40px_rgba(0,244,254,0.3)] sm:h-16 sm:rounded-t-full">
              <span className="mt-2 font-headline text-sm uppercase tracking-widest text-on-surface-variant">
                MÀN HÌNH
              </span>
            </div>

            <div className="flex flex-col gap-3">
              {seatGridRows.map((rowSeats, rowIndex) => (
                <div
                  key={`row-${rowIndex}`}
                  className="grid w-max gap-2"
                  style={{
                    gridTemplateColumns: `repeat(${showtime.columnCount}, minmax(2.5rem, 3rem))`,
                  }}
                >
                  {rowSeats.map((seat) => {
                    const isPending = pendingSeatCodes.includes(seat.code);
                    const isSelected = selectedSeatCodes.includes(seat.code);
                    const lockOwner = seat.lockedBy ?? null;
                    const lockIsOurs =
                      seat.status === "Locked" && lockOwner === currentUserId;

                    const isUnavailable =
                      seat.bookingId != null ||
                      seat.status === "Sold" ||
                      seat.status === "Disabled" ||
                      (seat.status === "Locked" &&
                        !lockIsOurs &&
                        !isSelected) ||
                      isPending;

                    const baseClass =
                      seat.type === "Regular"
                        ? "border-outline-variant/20 bg-surface-container-highest"
                        : seat.type === "VIP"
                          ? "border-amber-300/40 bg-amber-500/10"
                          : "border-fuchsia-300/40 bg-fuchsia-500/10";

                    const stateClass = isSelected
                      ? "border-secondary bg-secondary text-on-primary shadow-[0_0_8px_rgba(0,244,254,0.5)]"
                      : isUnavailable
                        ? "cursor-not-allowed border-outline-variant/20 bg-surface-dim text-on-surface-variant opacity-40"
                        : `${baseClass} text-on-background hover:border-primary/50 hover:text-primary`;

                    return (
                      <button
                        key={seat.id}
                        type="button"
                        onClick={() => void toggleSeat(seat.code)}
                        disabled={isUnavailable}
                        title={`${seat.code}`}
                        style={{
                          gridColumnStart: seat.column,
                          gridColumnEnd: `span ${seat.colSpan}`,
                        }}
                        className={`relative h-11 rounded-md border text-[11px] font-semibold transition-all flex items-center justify-center ${stateClass}`}
                      >
                        {isPending ? (
                          <span className="h-4 w-4 animate-spin rounded-full border-2 border-primary border-t-transparent" />
                        ) : (
                          seat.code
                        )}
                      </button>
                    );
                  })}
                </div>
              ))}
            </div>
          </div>

          <div className="mx-auto mt-6 flex w-max max-w-full flex-wrap justify-center gap-3 text-xs text-on-surface-variant">
            <span className="rounded border border-outline-variant/30 bg-surface-container px-2 py-1">
              Regular
            </span>
            <span className="rounded border border-amber-300/40 bg-amber-500/10 px-2 py-1">
              VIP
            </span>
            <span className="rounded border border-fuchsia-300/40 bg-fuchsia-500/10 px-2 py-1">
              Sweet/Couple
            </span>
            <span className="rounded border border-secondary bg-secondary/20 px-2 py-1">
              Đã chọn
            </span>
            <span className="rounded border border-outline-variant/30 bg-surface-dim px-2 py-1">
              Không khả dụng
            </span>
          </div>

          <p className="mx-auto mt-3 w-full max-w-2xl pb-6 text-center text-xs leading-relaxed sm:text-sm">
            <span className="block rounded-lg border border-amber-400/20 bg-amber-500/5 px-3 py-2.5 text-on-surface-variant">
              <span className="font-semibold text-amber-200/90">Lưu ý:</span>{" "}
              Sau 5 phút kể từ lúc chọn ghế, hệ thống sẽ tự động hủy nếu không
              tiến hành thanh toán.
            </span>
          </p>

          {actionError && (
            <div className="mx-auto mt-2 w-full pb-4">
              <div className="rounded border border-red-400/30 bg-red-500/10 px-3 py-2 text-sm text-red-200">
                {actionError}
              </div>
            </div>
          )}
        </section>

        {/* Sidebar Thanh toán */}
        <aside className="fixed bottom-0 left-0 right-0 z-40 max-h-[85vh] w-full overflow-y-auto rounded-t-2xl border-t border-outline-variant/20 bg-surface-container-low/95 p-4 shadow-[0_-10px_30px_rgba(0,0,0,0.8)] backdrop-blur-md md:sticky md:top-[72px] md:bottom-auto md:left-auto md:right-auto md:z-auto md:h-[calc(100vh-72px)] md:max-h-none md:w-80 md:shrink-0 md:self-start md:rounded-none md:border-l md:border-t-0 md:bg-surface-container-low md:p-6 md:shadow-none lg:w-96">
          {/* Header: Đã chọn */}
          <div className="mb-3 flex items-center justify-between md:mb-4">
            <h2 className="font-headline text-lg font-bold md:text-xl">
              Đã chọn
            </h2>
            <span className="rounded-sm border border-outline-variant/20 bg-surface-container-highest px-2 py-1 text-xs text-primary">
              {selectedSeats.length} Ghế
            </span>
          </div>

          {/* Danh sách ghế */}
          <div className="mb-4">
            {selectedSeats.length > 0 ? (
              <div className="space-y-2 max-h-[30vh] overflow-y-auto pr-1 md:max-h-[45vh] md:space-y-3">
                {/* Nhóm ghế theo đơn giá */}
                {Object.entries(
                  selectedSeats.reduce(
                    (acc, seat) => {
                      const price = seat.price ?? 0;
                      if (!acc[price]) acc[price] = [];
                      acc[price].push(seat);
                      return acc;
                    },
                    {} as Record<number, typeof selectedSeats>,
                  ),
                ).map(([price, seats]) => (
                  <div
                    key={price}
                    className="rounded-md border border-outline-variant/20 bg-surface-variant/40 p-3 md:p-4"
                  >
                    <div className="flex items-center justify-between gap-2">
                      {/* Danh sách các mã ghế cùng giá trên 1 dòng */}
                      <div className="flex flex-wrap items-center gap-1.5 overflow-hidden">
                        <span className="font-semibold text-sm md:text-base">
                          {seats.map((s) => s.code).join(", ")}
                        </span>
                      </div>
                      {/* Đơn giá */}
                      <span className="shrink-0 font-headline font-bold text-primary text-sm md:text-base">
                        {formatCurrency(Number(price))}
                      </span>
                    </div>
                  </div>
                ))}
              </div>
            ) : (
              <div className="rounded-md border border-outline-variant/20 bg-surface-variant/20 p-4 text-center text-xs text-on-surface-variant md:text-left md:text-sm">
                Chưa chọn ghế nào.
              </div>
            )}
          </div>

          {/* Tổng tiền */}
          <div className="mb-3 flex items-end justify-between border-t border-outline-variant/10 pt-3 md:mb-4 md:border-t-0 md:pt-0">
            <div>
              <p className="text-xs text-on-surface-variant md:text-sm">
                Tổng tiền
              </p>
              <p className="font-headline text-2xl font-bold text-primary md:text-3xl md:text-on-surface">
                {formatCurrency(totalAmount)}
              </p>
            </div>
          </div>

          {/* Nút thanh toán */}
          <button
            type="button"
            disabled={!canContinueCheckout}
            onClick={async () => {
              if (!canContinueCheckout) return;
              setActionError(null);
              setCheckoutNavigating(true);

              const selectedSeatIds = selectedSeats.map((s) => s.id);

              try {
                const validation = await validateSeatSelection(
                  showtime.id,
                  selectedSeatIds,
                );

                if (!validation.isValid) {
                  const errorMsg =
                    validation.message ||
                    "Lựa chọn ghế không hợp lệ. Vui lòng kiểm tra lại.";
                  warning(errorMsg);
                  setCheckoutNavigating(false);
                  return;
                }

                saveCheckoutDraft(showtime.id, {
                  selectedSeatIds: selectedSeatIds,
                });

                navigate(`/checkout?showtimeId=${showtime.id}`, {
                  state: {
                    showtimeId: showtime.id,
                    selectedSeatIds: selectedSeatIds,
                  },
                });
              } catch (error: unknown) {
                const errorMsg = getApiErrorMessage(
                  error,
                  "Không thể kiểm tra quy tắc chọn ghế. Vui lòng thử lại.",
                );
                warning(errorMsg);
                setCheckoutNavigating(false);
              }
            }}
            className="flex w-full items-center justify-center gap-2 rounded-md bg-gradient-to-br from-primary to-primary-container py-3 font-headline font-bold text-on-primary transition-all hover:shadow-[0_0_20px_rgba(0,244,254,0.4)] enabled:hover:brightness-105 enabled:active:scale-[0.99] disabled:cursor-not-allowed disabled:opacity-50 md:py-4"
          >
            {checkoutNavigating ? (
              <>
                <span
                  className="inline-block h-5 w-5 shrink-0 animate-spin rounded-full border-2 border-on-primary border-t-transparent"
                  aria-hidden
                />
                Đang xác nhận…
              </>
            ) : (
              <>
                Tiếp tục thanh toán
                <span className="material-symbols-outlined text-[1.25rem]">
                  arrow_forward
                </span>
              </>
            )}
          </button>
        </aside>
      </div>
      <AuthModal open={isAuthModalOpen} onOpenChange={setIsAuthModalOpen} />
    </main>
  );
}

export default ShowtimeSeatSelection;
