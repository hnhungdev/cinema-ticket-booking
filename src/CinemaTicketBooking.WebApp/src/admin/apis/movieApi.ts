import { httpClient } from "../../shared/apis/httpClient";
import type { PagedResult } from "../types/Common";
import type {
  CreateMovieDto,
  GetMovieRequest,
  MovieDto,
  UpdateMovieDto,
  UpdateReleasePeriodDto,
} from "../types/Movie";

export async function getMovies(
  request: GetMovieRequest = {},
): Promise<PagedResult<MovieDto>> {
  const response = await httpClient.get<PagedResult<MovieDto>>(
    `/api/admin/movies`,
    {
      params: {
        pageNumber: request.pageNumber ?? 1,
        pageSize: request.pageSize ?? 10,
        searchTerm: request.searchTerm,
        status: request.status,
      },
    },
  );
  return response.data;
}

export async function getMovieById(id: string): Promise<MovieDto> {
  const response = await httpClient.get<MovieDto>(`/api/admin/movies/${id}`);
  return response.data;
}

export async function createMovie(body: CreateMovieDto): Promise<{ id: string }> {
  const response = await httpClient.post<{ id: string }>(`/api/admin/movies`, body);
  return response.data;
}

export async function updateMovie(
  id: string,
  body: UpdateMovieDto,
): Promise<void> {
  await httpClient.put(`/api/admin/movies/${id}`, body);
}

export async function updateReleasePeriod(
  id: string,
  body: UpdateReleasePeriodDto,
): Promise<void> {
  await httpClient.patch(`/api/admin/movies/${id}/release-period`, body);
}

export async function deleteMovie(id: string): Promise<void> {
  await httpClient.delete(`/api/admin/movies/${id}`);
}

export async function uploadMoviePoster(file: File): Promise<string> {
  const formData = new FormData();
  formData.append("file", file);

  const response = await httpClient.post<{ success: boolean; url: string; message?: string }>(
    `/api/files/upload`,
    formData,
    {
      headers: {
        "Content-Type": "multipart/form-data",
      },
    },
  );

  return response.data.url;
}
