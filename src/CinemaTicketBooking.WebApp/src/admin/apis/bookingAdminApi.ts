import { httpClient } from "../../shared/apis/httpClient";
import type { PagedResult } from "../types/Common";
import type {
  AdminBookingItemDto,
  GetAdminBookingsRequest,
} from "../types/BookingAdmin";

export async function getAdminBookings(
  request: GetAdminBookingsRequest = {},
): Promise<PagedResult<AdminBookingItemDto>> {
  const response = await httpClient.get<PagedResult<AdminBookingItemDto>>(
    `/api/admin/bookings`,
    {
      params: {
        pageNumber: request.pageNumber ?? 1,
        pageSize: request.pageSize ?? 10,
        searchTerm: request.searchTerm || undefined,
        status: request.status !== "all" ? request.status : undefined,
        cinemaId: request.cinemaId || undefined,
        date: request.date || undefined,
      },
    },
  );
  return response.data;
}

export async function checkInBookingByCode(
  code: string,
): Promise<{ success: boolean; message: string; booking: AdminBookingItemDto }> {
  const cleanCode = code.trim().toUpperCase();
  const response = await httpClient.post<{
    success: boolean;
    message: string;
    booking: AdminBookingItemDto;
  }>(`/api/admin/bookings/check-in`, { code: cleanCode });
  return response.data;
}

export async function cancelBookingAdmin(bookingId: string): Promise<void> {
  await httpClient.put(`/api/admin/bookings/${bookingId}/cancel`);
}
