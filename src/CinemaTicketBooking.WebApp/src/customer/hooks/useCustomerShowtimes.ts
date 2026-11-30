import { useQuery } from "@tanstack/react-query";
import { getShowTimes, getShowTimeById } from "../apis/showtimeApi";

export const CUSTOMER_SHOWTIMES_KEY = ["customer", "showtimes"] as const;

export type CustomerShowtimeFilter = Parameters<typeof getShowTimes>[0];

export function useCustomerShowtimes(filter?: CustomerShowtimeFilter) {
  return useQuery({
    queryKey: [...CUSTOMER_SHOWTIMES_KEY, "list", filter],
    queryFn: () => getShowTimes(filter),
    staleTime: 2 * 60 * 1000,
  });
}

export function useCustomerShowtimeDetail(
  showtimeId?: string | null,
  options: { refetchOnMount?: boolean | "always" } = {},
) {
  return useQuery({
    queryKey: [...CUSTOMER_SHOWTIMES_KEY, "detail", showtimeId],
    queryFn: () => getShowTimeById(showtimeId!),
    enabled: Boolean(showtimeId),
    staleTime: 1 * 60 * 1000,
    refetchOnMount: options.refetchOnMount,
  });
}
