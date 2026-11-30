import {
  useQuery,
  useMutation,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import type {
  AdminBookingStatus,
  GetAdminBookingsRequest,
} from "../types/BookingAdmin";
import {
  getAdminBookings,
  checkInBookingByCode,
  cancelBookingAdmin,
} from "../apis/bookingAdminApi";

export const ADMIN_BOOKINGS_QUERY_KEY = ["admin", "bookings"] as const;

export interface UseAdminBookingsParams {
  pageNumber: number;
  pageSize: number;
  search?: string;
  statusFilter?: string;
  dateFilter?: string;
}

export function useAdminBookings(params: UseAdminBookingsParams) {
  const request: GetAdminBookingsRequest = {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    searchTerm: params.search?.trim() || undefined,
    status:
      params.statusFilter !== "all" ? (params.statusFilter as AdminBookingStatus) : undefined,
    date: params.dateFilter || undefined,
  };

  return useQuery({
    queryKey: [...ADMIN_BOOKINGS_QUERY_KEY, params],
    queryFn: () => getAdminBookings(request),
    placeholderData: keepPreviousData, // Giữ nguyên data cũ khi đổi trang hoặc search, bảng không bao giờ bị giật chớp!
  });
}

export function useCheckInBookingMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (code: string) => checkInBookingByCode(code),
    onSuccess: (res) => {
      // Tự động invalidate và cập nhật lại toàn bộ danh sách bookings ngầm
      queryClient.invalidateQueries({ queryKey: ADMIN_BOOKINGS_QUERY_KEY });
      return res;
    },
  });
}

export function useCancelBookingMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (bookingId: string) => cancelBookingAdmin(bookingId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_BOOKINGS_QUERY_KEY });
    },
  });
}
