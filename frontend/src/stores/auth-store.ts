"use client";

import { create } from "zustand";
import type { AuthResponse, UserProfileDto } from "@/types/api";

const ACCESS_TOKEN_KEY = "jamquest:access_token";
const REFRESH_TOKEN_KEY = "jamquest:refresh_token";
const USER_EMAIL_KEY = "jamquest:user_email";

interface AuthState {
  accessToken: string | null;
  refreshToken: string | null;
  email: string | null;
  userId: number | null;
  profile: UserProfileDto | null;
  hydrated: boolean;
  hydrate: () => void;
  setSession: (auth: AuthResponse) => void;
  setProfile: (profile: UserProfileDto | null) => void;
  clearSession: () => void;
}

function safeReadStorage(storage: Storage | undefined, key: string): string | null {
  try {
    return storage?.getItem(key) ?? null;
  } catch {
    return null;
  }
}

function safeWriteStorage(storage: Storage | undefined, key: string, value: string | null) {
  try {
    if (!storage) return;
    if (value === null) {
      storage.removeItem(key);
    } else {
      storage.setItem(key, value);
    }
  } catch {
    // Ignore storage quota / privacy-mode failures.
  }
}

export const useAuthStore = create<AuthState>((set) => ({
  accessToken: null,
  refreshToken: null,
  email: null,
  userId: null,
  profile: null,
  hydrated: false,

  hydrate: () => {
    if (typeof window === "undefined") return;
    const accessToken = safeReadStorage(window.sessionStorage, ACCESS_TOKEN_KEY);
    const refreshToken = safeReadStorage(window.localStorage, REFRESH_TOKEN_KEY);
    const email = safeReadStorage(window.localStorage, USER_EMAIL_KEY);
    set({
      accessToken,
      refreshToken,
      email,
      hydrated: true,
    });
  },

  setSession: (auth) => {
    if (typeof window !== "undefined") {
      safeWriteStorage(window.sessionStorage, ACCESS_TOKEN_KEY, auth.token);
      safeWriteStorage(window.localStorage, REFRESH_TOKEN_KEY, auth.refreshToken);
      safeWriteStorage(window.localStorage, USER_EMAIL_KEY, auth.email);
    }
    set({
      accessToken: auth.token,
      refreshToken: auth.refreshToken,
      email: auth.email,
      userId: auth.userId,
      hydrated: true,
    });
  },

  setProfile: (profile) =>
    set((state) => ({
      profile,
      email: profile?.email ?? state.email,
      userId: profile?.id ?? state.userId,
    })),

  clearSession: () => {
    if (typeof window !== "undefined") {
      safeWriteStorage(window.sessionStorage, ACCESS_TOKEN_KEY, null);
      safeWriteStorage(window.localStorage, REFRESH_TOKEN_KEY, null);
      safeWriteStorage(window.localStorage, USER_EMAIL_KEY, null);
    }
    set({
      accessToken: null,
      refreshToken: null,
      email: null,
      userId: null,
      profile: null,
      hydrated: true,
    });
  },
}));
