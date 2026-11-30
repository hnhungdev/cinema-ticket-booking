import { httpClient } from "../../shared/apis/httpClient";
import type { PagedResult } from "../types/Common";
import type {
  CreateScreenDto,
  GetScreenRequest,
  ScreenDetailDto,
  ScreenDto,
  UpdateScreenDto,
} from "../types/Screen";

export async function getScreens(
  request: GetScreenRequest = {},
): Promise<PagedResult<ScreenDto>> {
  const response = await httpClient.get<PagedResult<ScreenDto>>(
    `/api/admin/screens`,
    {
      params: {
        cinemaId: request.cinemaId || undefined,
        searchTerm: request.searchTerm || undefined,
        pageNumber: request.pageNumber ?? 1,
        pageSize: request.pageSize ?? 10,
      },
    },
  );
  return response.data;
}

export async function getScreenById(id: string): Promise<ScreenDetailDto> {
  const response = await httpClient.get<ScreenDetailDto>(
    `/api/admin/screens/${id}`,
  );
  return response.data;
}

export async function createScreen(
  body: CreateScreenDto,
): Promise<{ id: string }> {
  const response = await httpClient.post<{ id: string }>(
    `/api/admin/screens`,
    body,
  );
  return response.data;
}

export async function updateScreen(
  id: string,
  body: UpdateScreenDto,
): Promise<void> {
  await httpClient.put(`/api/admin/screens/${id}`, body);
}

export async function activateScreen(id: string): Promise<void> {
  await httpClient.patch(`/api/admin/screens/${id}/activate`);
}

export async function deactivateScreen(id: string): Promise<void> {
  await httpClient.patch(`/api/admin/screens/${id}/deactivate`);
}

export async function activateScreenSeat(
  screenId: string,
  seatId: string,
): Promise<void> {
  await httpClient.patch(
    `/api/admin/screens/${screenId}/seats/${seatId}/activate`,
  );
}

export async function deactivateScreenSeat(
  screenId: string,
  seatId: string,
): Promise<void> {
  await httpClient.patch(
    `/api/admin/screens/${screenId}/seats/${seatId}/deactivate`,
  );
}
