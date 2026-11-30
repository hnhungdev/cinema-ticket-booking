import { httpClient } from "../../shared/apis/httpClient";
import {
  type PaymentGatewayOptionDto,
  type PaymentResultDto,
} from "../types/Payment";

export async function getAvailableGateways(): Promise<
  PaymentGatewayOptionDto[]
> {
  const response = await httpClient.get<PaymentGatewayOptionDto[]>(
    "/api/payments/gateways",
  );
  return response.data;
}

export { isRedirectBehavior } from "../types/Payment";

export async function getPaymentResultByTxn(
  txnRef: string,
): Promise<PaymentResultDto> {
  const res = await httpClient.get<PaymentResultDto>("/api/payments/result", {
    params: { txnRef },
  });
  return res.data;
}

export async function completeMockPayment(
  gatewayTransactionId: string,
  succeed: boolean,
): Promise<void> {
  await httpClient.post("/api/payments/mock/complete", {
    gatewayTransactionId,
    succeed,
  });
}
