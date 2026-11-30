import { httpClient } from "../../shared/apis/httpClient";
import type { DashboardData } from "../types/Dashboard";

export async function getDashboardData(): Promise<DashboardData> {
  const response = await httpClient.get<DashboardData>("/api/admin/dashboard");
  return response.data;
}
