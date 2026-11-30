import { httpClient } from "../../shared/apis/httpClient";
import type { PagedResult } from "../types/Common";
import type {
  ConfigurePricingPolicyDto,
  GetPricingPoliciesRequest,
  PricingPolicyDto,
} from "../types/Pricing";

export async function getPricingPolicies(
  request: GetPricingPoliciesRequest = {},
): Promise<PagedResult<PricingPolicyDto>> {
  const response = await httpClient.get<PagedResult<PricingPolicyDto>>(
    `/api/admin/pricing`,
    {
      params: {
        pageNumber: request.pageNumber ?? 1,
        pageSize: request.pageSize ?? 10,
        cinemaId: request.cinemaId || undefined,
        screenType: request.screenType || undefined,
        seatType: request.seatType || undefined,
      },
    },
  );
  return response.data;
}

export async function configurePricingPolicies(
  dto: ConfigurePricingPolicyDto,
): Promise<{ success: boolean; message: string }> {
  const response = await httpClient.post<{
    success: boolean;
    message: string;
  }>(`/api/admin/pricing/configure`, dto);
  return response.data;
}
