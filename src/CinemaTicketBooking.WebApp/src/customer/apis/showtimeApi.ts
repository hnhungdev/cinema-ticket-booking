import { httpClient } from "../../shared/apis/httpClient";
import { type ShowTimeDetailDto, type ShowTimeDto } from "../types/ShowTime";

type GetShowTimesParams = {
  movieId?: string;
  cinemaId?: string;
  screenId?: string;
  status?: "Upcoming" | "Showing" | "Completed" | "Cancelled";
  date?: string;
};

export async function getShowTimes(
  params?: GetShowTimesParams,
): Promise<ShowTimeDto[]> {
  const response = await httpClient.get<ShowTimeDto[]>("/api/showtimes", {
    params,
  });
  return response.data;
}

export async function getShowTimeById(
  showtimeId: string,
): Promise<ShowTimeDetailDto> {
  const response = await httpClient.get<ShowTimeDetailDto>(
    `/api/showtimes/${showtimeId}`,
  );
  return response.data;
}

export async function lockShowTimeSeat(
  showtimeId: string,
  seatId: string,
): Promise<void> {
  await httpClient.post(`/api/showtimes/${showtimeId}/seats/${seatId}/lock`);
}

export async function releaseShowTimeSeat(
  showtimeId: string,
  seatId: string,
): Promise<void> {
  await httpClient.post(`/api/showtimes/${showtimeId}/seats/${seatId}/release`);
}

export type SeatValidationResult = {
  isValid: boolean;
  message?: string;
};

export async function validateSeatSelection(
  showtimeId: string,
  seatIds: string[],
): Promise<SeatValidationResult> {
  const response = await httpClient.post<SeatValidationResult>(
    `/api/showtimes/${showtimeId}/seats/validate-selection`,
    seatIds,
  );
  return response.data;
}
