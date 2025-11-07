import { create } from "zustand";

export type SessionStatus = "idle" | "authenticating" | "authenticated" | "error";

type SessionState = {
  accessToken: string | null;
  status: SessionStatus;
  error: string | null;
  setAccessToken: (token: string | null) => void;
  setStatus: (status: SessionStatus, error?: string | null) => void;
};

export const sessionStore = create<SessionState>((set) => ({
  accessToken: null,
  status: "idle",
  error: null,
  setAccessToken: (token) => set({ accessToken: token }),
  setStatus: (status, error = null) => set({ status, error }),
}));

export const useSessionStore = sessionStore;
