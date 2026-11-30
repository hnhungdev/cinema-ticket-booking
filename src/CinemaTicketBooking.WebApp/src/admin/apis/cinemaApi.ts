import { httpClient } from "../../shared/apis/httpClient";
import type { PagedResult } from "../types/Common";
import type {
  CinemaDto,
  CreateCinemaDto,
  GetCinemaRequest,
  UpdateCinemaDto,
} from "../types/Cinema";

export async function getCinemas(
  request: GetCinemaRequest = {},
): Promise<PagedResult<CinemaDto>> {
  const response = await httpClient.get<PagedResult<CinemaDto>>(
    `/api/admin/cinemas`,
    {
      params: {
        searchTerm: request.searchTerm,
        pageNumber: request.pageNumber ?? 1,
        pageSize: request.pageSize ?? 10,
      },
    },
  );
  return response.data;
}

export async function getCinemaById(id: string): Promise<CinemaDto> {
  const response = await httpClient.get<CinemaDto>(`/api/admin/cinemas/${id}`);
  return response.data;
}

export async function createCinema(
  body: CreateCinemaDto,
): Promise<{ id: string }> {
  const response = await httpClient.post<{ id: string }>(
    `/api/admin/cinemas`,
    body,
  );
  return response.data;
}

export async function updateCinema(
  id: string,
  body: UpdateCinemaDto,
): Promise<void> {
  await httpClient.put(`/api/admin/cinemas/${id}`, body);
}

export async function activateCinema(id: string): Promise<void> {
  await httpClient.patch(`/api/admin/cinemas/${id}/activate`);
}

export async function deactivateCinema(id: string): Promise<void> {
  await httpClient.patch(`/api/admin/cinemas/${id}/deactivate`);
}

export async function uploadCinemaImage(file: File): Promise<string> {
  const formData = new FormData();
  formData.append("file", file);

  const response = await httpClient.post<{
    success: boolean;
    url: string;
    message?: string;
  }>(`/api/files/upload`, formData, {
    headers: {
      "Content-Type": "multipart/form-data",
    },
  });

  return response.data.url;
}
