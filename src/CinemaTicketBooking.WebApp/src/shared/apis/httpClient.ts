import axios, { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { useAuthStore } from "../stores/auth-store";

export const httpClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5048",
  withCredentials: true,
  headers: {
    "Content-Type": "application/json",
  },
});

interface RetryRequest extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

let refreshPromise: Promise<string> | null = null;

httpClient.interceptors.request.use((config) => {
  const token = useAuthStore.getState().accessToken;

  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
});

httpClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const original = error.config as RetryRequest;

    if (!original) {
      return Promise.reject(error);
    }

    if (
      original.url?.includes("/api/auth/login") ||
      original.url?.includes("/api/auth/refresh-access-token")
    ) {
      return Promise.reject(error);
    }

    if (error.response?.status !== 401 || original._retry) {
      return Promise.reject(error);
    }

    original._retry = true;

    try {
      if (!refreshPromise) {
        refreshPromise = httpClient
          .post("/api/auth/refresh-access-token")
          .then((res) => {
            const token = res.data.accessToken;

            useAuthStore.setState({
              accessToken: token,
              isAuthenticated: true,
            });

            return token;
          })
          .finally(() => {
            refreshPromise = null;
          });
      }

      const token = await refreshPromise;

      original.headers.Authorization = `Bearer ${token}`;

      return httpClient(original);
    } catch {
      useAuthStore.getState().logout();

      window.location.href = "/login";

      return Promise.reject(error);
    }
  },
);
