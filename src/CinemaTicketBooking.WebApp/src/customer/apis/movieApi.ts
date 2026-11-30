import { httpClient } from "../../shared/apis/httpClient";
import { type MovieDto } from "../types/Movie";

export async function getMovies(): Promise<MovieDto[]> {
  const response = await httpClient.get<MovieDto[]>("/api/movies");
  return response.data;
}

export async function getUpcomingAndNowShowingMovies(): Promise<MovieDto[]> {
  const response = await httpClient.get<MovieDto[]>(
    "/api/movies/upcoming-now-showing",
  );
  return response.data;
}

export async function getMovieById(id: string): Promise<MovieDto> {
  const response = await httpClient.get<MovieDto>(`/api/movies/${id}`);
  return response.data;
}
