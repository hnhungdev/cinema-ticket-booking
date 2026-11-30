import { httpClient } from "../../shared/apis/httpClient";
import type { PagedResult } from "../types/Common";
import type {
  ConcessionDto,
  CreateConcessionDto,
  GetConcessionsRequest,
  UpdateConcessionDto,
} from "../types/Concession";

export async function getAdminConcessions(
  request: GetConcessionsRequest = {},
): Promise<PagedResult<ConcessionDto>> {
  const response = await httpClient.get<PagedResult<ConcessionDto>>(
    `/api/admin/concessions`,
    {
      params: {
        pageNumber: request.pageNumber ?? 1,
        pageSize: request.pageSize ?? 5,
        searchTerm: request.searchTerm || undefined,
      },
    },
  );
  return response.data;
}

export async function createConcession(
  body: CreateConcessionDto,
): Promise<{ id: string }> {
  const response = await httpClient.post<{ id: string }>(
    `/api/admin/concessions`,
    body,
  );
  return response.data;
}

export async function updateConcession(
  id: string,
  body: UpdateConcessionDto,
): Promise<void> {
  await httpClient.put(`/api/admin/concessions/${id}`, body);
}

export async function deleteConcession(id: string): Promise<void> {
  await httpClient.delete(`/api/admin/concessions/${id}`);
}

export async function activateConcession(id: string): Promise<void> {
  await httpClient.patch(`/api/admin/concessions/${id}/activate`);
}

export async function deactivateConcession(id: string): Promise<void> {
  await httpClient.patch(`/api/admin/concessions/${id}/deactivate`);
}

export async function uploadConcessionImage(file: File): Promise<string> {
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
