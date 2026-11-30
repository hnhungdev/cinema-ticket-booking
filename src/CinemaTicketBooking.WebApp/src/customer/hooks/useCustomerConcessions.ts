import { useQuery } from "@tanstack/react-query";
import { getConcessions } from "../apis/concessionApi";

export const CUSTOMER_CONCESSIONS_KEY = ["customer", "concessions"] as const;

export function useCustomerConcessions() {
  return useQuery({
    queryKey: CUSTOMER_CONCESSIONS_KEY,
    queryFn: getConcessions,
    staleTime: 5 * 60 * 1000,
  });
}
