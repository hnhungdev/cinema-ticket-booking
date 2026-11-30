import {
  useQuery,
  useMutation,
  useQueryClient,
  keepPreviousData,
} from "@tanstack/react-query";
import type {
  ConfigurePricingPolicyDto,
  GetPricingPoliciesRequest,
} from "../types/Pricing";
import {
  getPricingPolicies,
  configurePricingPolicies,
  //resetPricingPolicies,
} from "../apis/pricingApi";

export const ADMIN_PRICING_QUERY_KEY = ["admin", "pricing"] as const;

export interface UsePricingParams {
  pageNumber: number;
  pageSize: number;
  cinemaId?: string;
  screenType?: string;
  seatType?: string;
}

export function usePricing(params: UsePricingParams) {
  const request: GetPricingPoliciesRequest = {
    pageNumber: params.pageNumber,
    pageSize: params.pageSize,
    cinemaId: params.cinemaId && params.cinemaId !== "all" ? params.cinemaId : undefined,
    screenType: params.screenType && params.screenType !== "all" ? params.screenType : undefined,
    seatType: params.seatType && params.seatType !== "all" ? params.seatType : undefined,
  };

  return useQuery({
    queryKey: [...ADMIN_PRICING_QUERY_KEY, params],
    queryFn: () => getPricingPolicies(request),
    placeholderData: keepPreviousData,
  });
}

export function useConfigurePricingMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: ConfigurePricingPolicyDto) =>
      configurePricingPolicies(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ADMIN_PRICING_QUERY_KEY });
    },
  });
}

// export function useResetPricingMutation() {
//   const queryClient = useQueryClient();
//   return useMutation({
//     mutationFn: () => resetPricingPolicies(),
//     onSuccess: () => {
//       queryClient.invalidateQueries({ queryKey: ADMIN_PRICING_QUERY_KEY });
//     },
//   });
// }
