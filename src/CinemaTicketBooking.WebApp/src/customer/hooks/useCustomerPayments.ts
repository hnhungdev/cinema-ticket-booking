import { useQuery } from "@tanstack/react-query";
import {
  getAvailableGateways,
  getPaymentResultByTxn,
} from "../apis/paymentApi";

export const CUSTOMER_PAYMENTS_KEY = ["customer", "payments"] as const;

export function useAvailablePaymentGateways() {
  return useQuery({
    queryKey: [...CUSTOMER_PAYMENTS_KEY, "gateways"],
    queryFn: getAvailableGateways,
    staleTime: 5 * 60 * 1000,
  });
}

export function usePaymentResult(txnRef?: string | null, userId?: string) {
  return useQuery({
    queryKey: [...CUSTOMER_PAYMENTS_KEY, "result", txnRef, userId],
    queryFn: () => getPaymentResultByTxn(txnRef!),
    enabled: Boolean(txnRef && userId),
    staleTime: 2 * 60 * 1000,
    retry: 1,
  });
}
