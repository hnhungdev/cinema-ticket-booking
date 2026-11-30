export type PaymentRedirectBehavior = "Redirect" | "QrCode" | 0 | 1;

export type PaymentGatewayOptionDto = {
  method: string;
  displayName: string;
  redirectBehavior: PaymentRedirectBehavior;
  icon: string;
};

export function isRedirectBehavior(
  value: PaymentRedirectBehavior | null | undefined,
): "Redirect" | "QrCode" {
  if (value === 0 || value === "Redirect") {
    return "Redirect";
  }
  return "QrCode";
}

export type BookingStatus =
  | "Pending"
  | "Success"
  | "Confirmed"
  | "Cancelled"
  | "CheckedIn"
  | "Expired";

export type PaymentAttemptStatus =
  | "Pending"
  | "Success"
  | "Failed"
  | "Expired"
  | "Cancelled";

export type PaymentResultDto = {
  bookingId: string;
  paymentTransactionId: string;
  bookingStatus: BookingStatus;
  paymentStatus: PaymentAttemptStatus;
  canRetry: boolean;
  movieName: string;
  cinemaName: string;
  showDate: string;
  startTime: string;
  screenCode: string;
  seats: string[];
  totalPrice: number;
  checkInCode: string;
};
