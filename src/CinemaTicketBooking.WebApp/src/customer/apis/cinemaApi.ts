import { httpClient } from "../../shared/apis/httpClient";
import { type CinemaDto } from "../types/Cinema";

export async function getCinemas(): Promise<CinemaDto[]> {
  const response = await httpClient.get<CinemaDto[]>("/api/cinemas");
  return response.data;
}
