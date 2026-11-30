export type LoginRequest = {
  email: string;
  password: string;
};

export interface User {
  id: string;
  email: string;
  username: string;
  fullName: string;
  phoneNumber: string;
  roles?: string[];
  permissions?: string[];
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;

  user: User;
}

export type RegisterRequest = {
  email: string;
  fullName: string;
  phoneNumber: string;
};

export type VerifyRegisterOtpRequest = {
  email: string;
  otp: string;
  password: string;
};

export type ForgotPasswordRequest = {
  email: string;
};

export type ResetPasswordWithOtpRequest = {
  email: string;
  otp: string;
  newPassword: string;
};

export type ChangePasswordRequest = {
  currentPassword: string;
  newPassword: string;
};
