import { httpClient } from "../../shared/apis/httpClient";
import { type ConcessionDto } from "../types/Concession";

export async function getConcessions(): Promise<ConcessionDto[]> {
  const response = await httpClient.get<ConcessionDto[]>("/api/concessions");
  return response.data;
}
