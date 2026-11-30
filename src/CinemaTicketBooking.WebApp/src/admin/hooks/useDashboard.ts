import { useQuery } from "@tanstack/react-query";
import { getDashboardData } from "../apis/dashboardApi";

export const ADMIN_DASHBOARD_QUERY_KEY = ["admin", "dashboard"] as const;

export function useDashboard() {
  return useQuery({
    queryKey: ADMIN_DASHBOARD_QUERY_KEY,
    queryFn: () => getDashboardData(),
    staleTime: 1000 * 60 * 2, // 2 phút cache
  });
}
