import { create } from "zustand";
import type { LoginResponse, User } from "../types/Auth";
import { httpClient } from "../apis/httpClient";

interface AuthState {
  accessToken: string | null;
  user: User | null;
  isAuthenticated: boolean;
  isInitialized: boolean;

  login: (data: LoginResponse) => void;
  logout: () => void;
  initialize: () => Promise<void>;
}

export const useAuthStore = create<AuthState>((set) => ({
  accessToken: null,
  user: null,
  isAuthenticated: false,
  isInitialized: false,

  login: (data) => {
    localStorage.setItem("user", JSON.stringify(data.user));

    set({
      accessToken: data.accessToken,
      user: data.user,
      isAuthenticated: true,
      isInitialized: true,
    });
  },

  logout: () => {
    localStorage.removeItem("user");

    set({
      accessToken: null,
      user: null,
      isAuthenticated: false,
      isInitialized: true,
    });
  },

  initialize: async () => {
    const json = localStorage.getItem("user");

    if (!json) {
      set({ isInitialized: true });
      return;
    }

    const user = JSON.parse(json) as User;

    try {
      const response = await httpClient.post("/api/auth/refresh-access-token");

      set({
        user,
        accessToken: response.data.accessToken,
        isAuthenticated: true,
        isInitialized: true,
      });
    } catch {
      localStorage.removeItem("user");

      set({
        accessToken: null,
        user: null,
        isAuthenticated: false,
        isInitialized: true,
      });
    }
  },
}));
