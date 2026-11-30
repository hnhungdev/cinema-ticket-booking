import { httpClient } from "../../shared/apis/httpClient";
import type {
  CreateShowTimeDto,
  ShowTimeCalendarModel,
  ShowtimeMasterData,
  ShowtimeSeatSelectionData,
} from "../types/ShowTime";

export async function getShowtimeCalendar(
  date: string,
): Promise<ShowTimeCalendarModel[]> {
  const response = await httpClient.get<ShowTimeCalendarModel[]>(
    `/api/admin/showtimes/calendar`,
    {
      params: { date },
    },
  );
  return response.data;
}

export async function createShowtime(
  body: CreateShowTimeDto,
): Promise<{ success: boolean; message?: string }> {
  const response = await httpClient.post<{ success: boolean; message?: string }>(
    `/api/admin/showtimes`,
    body,
  );
  return response.data;
}

export async function deleteShowtime(id: string): Promise<void> {
  await httpClient.delete(`/api/admin/showtimes/${id}`);
}

export async function getMasterDataForCreate(): Promise<ShowtimeMasterData> {
  const response = await httpClient.get<{
    success: boolean;
    movies: ShowtimeMasterData["movies"];
    cinemas: ShowtimeMasterData["cinemas"];
  }>(`/api/admin/showtimes/master-data`);

  return {
    movies: response.data.movies || [],
    cinemas: response.data.cinemas || [],
  };
}

export async function getShowtimeSeatData(
  id: string,
): Promise<ShowtimeSeatSelectionData> {
  const response = await httpClient.get<ShowtimeSeatSelectionData>(
    `/api/admin/showtimes/seat-selection-data/${id}`,
  );
  return response.data;
}
