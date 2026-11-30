import { type PaymentRedirectBehavior } from "./Payment";

export type CreateBookingRequest = {
  showTimeId: string;
  customerId: string;
  customerName: string;
  customerEmail: string;
  customerPhoneNumber: string;
  selectedSeatIds: string[];
  concessions: { concessionId: string; quantity: number }[];
  paymentMethod: string;
  ipAddress: string;
};

export type CreateBookingResponse = {
  bookingId: string;
  paymentExpiresAt: string;
  totalAmount: number;
  paymentStatus: string;
  paymentUrl: string | null;
  redirectBehavior: PaymentRedirectBehavior | null;
};

export type GetBookingHistoryRequest = {
  pageNumber?: number;
  pageSize?: number;
  date?: string;
};

export type ApiBookingStatus =
  | "Pending"
  | "Confirmed"
  | "Cancelled"
  | "CheckedIn"
  | "Expired";

export type PaymentStatus =
  | "Pending"
  | "Success"
  | "Failed"
  | "Expired"
  | "Cancelled";

export type BookingHistoryItemDto = {
  bookingId: string;
  bookingCode: string;
  createdAt: string;
  status: ApiBookingStatus;
  cinemaName: string;
  screenCode: string;
  movieName: string;
  showTimeDate: string;
  showTimeStartAt: string;
  totalAmount: number;
  movieThumbnailUrl: string;
};

export type BookingTicket = {
  seatCode: string;
  price: number;
};

export type BookingConcession = {
  concessionId: string;
  name: string;
  quantity: number;
  amount: number;
};

export type BookingDetailsDto = BookingHistoryItemDto & {
  paymentExpiresAt: string | null;
  canRetryPayment: boolean;
  paymentStatus: string;
  paymentUrl: string | null;
  gatewayTransactionId: string | null;
  checkinQrCode: string | null;
  tickets: BookingTicket[];
  concessions: BookingConcession[];
};

export type RetryPaymentRequest = {
  customerId: string;
  paymentMethod: string;
  ipAddress: string;
};

export function normalizeBookingStatus(
  status: ApiBookingStatus | (string & {}),
): {
  label: string;
  className: string;
} {
  switch (status) {
    case "Pending":
      return {
        label: "Chờ thanh toán",
        className: "bg-amber-500/10 text-amber-300 border-amber-300/30",
      };

    case "Confirmed":
      return {
        label: "Đã xác nhận",
        className: "bg-emerald-500/10 text-emerald-300 border-emerald-300/30",
      };

    case "CheckedIn":
      return {
        label: "Đã check-in",
        className: "bg-sky-500/10 text-sky-300 border-sky-300/30",
      };

    case "Cancelled":
      return {
        label: "Đã hủy đơn",
        className: "bg-rose-500/10 text-rose-300 border-rose-300/30",
      };

    case "Expired":
      return {
        label: "Đã hết hạn",
        className: "bg-slate-500/10 text-slate-300 border-slate-300/30",
      };

    default:
      return {
        label: status || "Không xác định",
        className:
          "bg-surface-container-high text-on-surface border-outline-variant/30",
      };
  }
}

export function normalizePaymentStatus(status: PaymentStatus | (string & {})): {
  label: string;
  icon: string;
  className: string;
} {
  switch (status) {
    case "Pending":
      return {
        label: "Chờ thanh toán",
        icon: "hourglass_top",
        className: "bg-amber-500/10 text-amber-300 border-amber-300/30",
      };

    case "Success":
      return {
        label: "Đã thanh toán",
        icon: "check_circle",
        className: "bg-emerald-500/10 text-emerald-300 border-emerald-300/30",
      };

    case "Failed":
      return {
        label: "Thanh toán thất bại",
        icon: "cancel",
        className: "bg-rose-500/10 text-rose-300 border-rose-300/30",
      };

    case "Expired":
      return {
        label: "Thanh toán hết hạn",
        icon: "timer_off",
        className: "bg-slate-500/10 text-slate-300 border-slate-300/30",
      };

    case "Cancelled":
      return {
        label: "Đã hủy thanh toán",
        icon: "block",
        className: "bg-rose-500/10 text-rose-300 border-rose-300/30",
      };

    default:
      return {
        label: status || "Không xác định",
        icon: "help",
        className: "bg-gray-500/10 text-gray-300 border-gray-300/30",
      };
  }
}
