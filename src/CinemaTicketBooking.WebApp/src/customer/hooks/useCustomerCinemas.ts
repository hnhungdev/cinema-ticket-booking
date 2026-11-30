import { useQuery } from "@tanstack/react-query";
import { getCinemas } from "../apis/cinemaApi";

export const CUSTOMER_CINEMAS_KEY = ["customer", "cinemas"] as const;

export function useCustomerCinemas() {
  return useQuery({
    queryKey: CUSTOMER_CINEMAS_KEY,
    queryFn: getCinemas,
    staleTime: 10 * 60 * 1000,
  });
}
