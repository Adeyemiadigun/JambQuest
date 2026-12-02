import { apiRequest } from "./client";
import type {
  AuthResponse,
  ChangePasswordRequest,
  LoginRequest,
  RefreshTokenRequest,
  RegisterRequest,
  UserProfileDto,
} from "@/types/api";

export const authApi = {
  register: (payload: RegisterRequest) =>
    apiRequest<AuthResponse>("/auth/register", {
      method: "POST",
      body: payload,
      skipAuth: true,
    }),

  login: (payload: LoginRequest) =>
    apiRequest<AuthResponse>("/auth/login", {
      method: "POST",
      body: payload,
      skipAuth: true,
    }),

  refresh: (payload: RefreshTokenRequest) =>
    apiRequest<AuthResponse>("/auth/refresh", {
      method: "POST",
      body: payload,
      skipAuth: true,
    }),

  revoke: (payload: RefreshTokenRequest) =>
    apiRequest<void>("/auth/revoke", {
      method: "POST",
      body: payload,
    }),

  me: () => apiRequest<UserProfileDto>("/auth/me", { method: "GET" }),

  changePassword: (payload: ChangePasswordRequest) =>
    apiRequest<void>("/auth/change-password", {
      method: "POST",
      body: payload,
    }),

  logoutAll: () =>
    apiRequest<void>("/auth/logout-all", {
      method: "POST",
    }),
};
