import {
  useQuery,
  useMutation,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import {
  getBookingHistory,
  getBookingById,
  createBooking,
  retryPayment,
  cancelBooking,
} from "../apis/bookingApi";
import type {
  CreateBookingRequest,
  RetryPaymentRequest,
} from "../types/Booking";

export const CUSTOMER_BOOKINGS_KEY = ["customer", "bookings"] as const;

export function useCustomerBookingHistory(
  pageNumber: number = 1,
  pageSize: number = 10,
  date?: string,
  enabled: boolean = true,
) {
  return useQuery({
    queryKey: [
      ...CUSTOMER_BOOKINGS_KEY,
      "history",
      { pageNumber, pageSize, date },
    ],
    queryFn: () =>
      getBookingHistory({
        pageNumber,
        pageSize,
        date,
      }),
    enabled,
    placeholderData: keepPreviousData,
    staleTime: 60 * 1000,
  });
}

export function useCustomerBookingById(bookingId?: string | null) {
  return useQuery({
    queryKey: [...CUSTOMER_BOOKINGS_KEY, "detail", bookingId],
    queryFn: () => getBookingById(bookingId!),
    enabled: Boolean(bookingId),
    staleTime: 60 * 1000,
  });
}

export function useCreateBookingMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: CreateBookingRequest) => createBooking(body),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: CUSTOMER_BOOKINGS_KEY });
    },
  });
}

export function useRetryPaymentMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      bookingId,
      body,
    }: {
      bookingId: string;
      body: RetryPaymentRequest;
    }) => retryPayment(bookingId, body),
    onSuccess: (_, variables) => {
      queryClient.invalidateQueries({
        queryKey: [...CUSTOMER_BOOKINGS_KEY, "detail", variables.bookingId],
      });
      queryClient.invalidateQueries({ queryKey: CUSTOMER_BOOKINGS_KEY });
    },
  });
}

export function useCancelBookingMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (bookingId: string) => cancelBooking(bookingId),
    onSuccess: (_, bookingId) => {
      queryClient.invalidateQueries({
        queryKey: [...CUSTOMER_BOOKINGS_KEY, "detail", bookingId],
      });
      queryClient.invalidateQueries({ queryKey: CUSTOMER_BOOKINGS_KEY });
    },
  });
}
