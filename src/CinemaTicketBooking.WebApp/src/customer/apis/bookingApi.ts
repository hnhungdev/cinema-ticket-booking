import { httpClient } from "../../shared/apis/httpClient";
import {
  type CreateBookingRequest,
  type CreateBookingResponse,
  type RetryPaymentRequest,
  type BookingDetailsDto,
  type BookingHistoryItemDto,
  type GetBookingHistoryRequest,
} from "../types/Booking";
import { type PagedResult } from "../../shared/types/Common";

export async function createBooking(
  body: CreateBookingRequest,
): Promise<CreateBookingResponse> {
  const response = await httpClient.post<CreateBookingResponse>(
    "/api/bookings",
    body,
  );

  return response.data;
}

export async function retryPayment(
  bookingId: string,
  body: RetryPaymentRequest,
): Promise<CreateBookingResponse> {
  const response = await httpClient.post<CreateBookingResponse>(
    `/api/bookings/${bookingId}/retry-payment`,
    body,
  );
  return response.data;
}

export async function cancelBooking(bookingId: string): Promise<void> {
  await httpClient.put(`/api/bookings/${bookingId}/cancel`);
}

export async function getBookingById(
  bookingId: string,
): Promise<BookingDetailsDto> {
  const response = await httpClient.get<BookingDetailsDto>(
    `/api/bookings/${bookingId}`,
  );
  return response.data;
}

export async function getBookingHistory(
  request: GetBookingHistoryRequest = {},
): Promise<PagedResult<BookingHistoryItemDto>> {
  const response = await httpClient.get<PagedResult<BookingHistoryItemDto>>(
    `/api/bookings/history`,
    {
      params: {
        pageNumber: request.pageNumber ?? 1,
        pageSize: request.pageSize ?? 10,
        date: request.date,
      },
    },
  );
  return response.data;
}
