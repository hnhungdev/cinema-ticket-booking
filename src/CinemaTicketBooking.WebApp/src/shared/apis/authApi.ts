import { httpClient } from "./httpClient";
import {
  type LoginRequest,
  type RegisterRequest,
  type ForgotPasswordRequest,
  type ChangePasswordRequest,
  type LoginResponse,
  type ResetPasswordWithOtpRequest,
  type VerifyRegisterOtpRequest,
} from "../types/Auth";

export async function login(body: LoginRequest): Promise<LoginResponse> {
  const response = await httpClient.post<LoginResponse>(
    "/api/auth/login",
    body,
    {
      withCredentials: true,
    },
  );
  return response.data;
}

export async function register(body: RegisterRequest): Promise<void> {
  await httpClient.post<void>("/api/auth/register", body, {
    withCredentials: true,
  });
}

export async function verifyRegisterOtp(
  body: VerifyRegisterOtpRequest,
): Promise<void> {
  await httpClient.post("/api/auth/verify-registration-otp", body, {
    withCredentials: true,
  });
}

export async function forgotPassword(
  body: ForgotPasswordRequest,
): Promise<void> {
  await httpClient.post("/api/auth/reset-password", body, {
    withCredentials: true,
  });
}

export async function resetPasswordWithOtp(
  body: ResetPasswordWithOtpRequest,
): Promise<void> {
  await httpClient.post("/api/auth/verify-password-reset-otp", body, {
    withCredentials: true,
  });
}

export async function logout(): Promise<void> {
  await httpClient.post("/api/auth/logout", undefined, {
    withCredentials: true,
  });
}

export async function changePassword(
  body: ChangePasswordRequest,
): Promise<void> {
  await httpClient.post("/api/auth/change-password", body, {
    withCredentials: true,
  });
}
