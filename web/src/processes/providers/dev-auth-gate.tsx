"use client";

import { useEffect } from "react";
import { useMutation } from "@tanstack/react-query";
import { loginWithPassword } from "@shared/api/auth";
import { DEV_EMAIL, DEV_PASSWORD } from "@shared/config/env";
import { useSessionStore } from "@entities/session";
import { toast } from "sonner";

const STORAGE_KEY = "bizoptimizer_access_token";

export function DevAuthGate() {
  const email = DEV_EMAIL();
  const password = DEV_PASSWORD();
  const { accessToken, status, setAccessToken, setStatus } = useSessionStore();

  useEffect(() => {
    if (typeof window === "undefined") {
      return;
    }
    const cachedToken = window.sessionStorage.getItem(STORAGE_KEY);
    if (cachedToken && !accessToken) {
      setAccessToken(cachedToken);
      setStatus("authenticated");
    }
  }, [accessToken, setAccessToken, setStatus]);

  const mutation = useMutation({
    mutationKey: ["dev-auth-login"],
    mutationFn: async () => {
      if (!email || !password) {
        throw new Error("Credentials are not configured. Set NEXT_PUBLIC_DEV_EMAIL and NEXT_PUBLIC_DEV_PASSWORD.");
      }
      const { access_token } = await loginWithPassword({ username: email, password });
      return access_token;
    },
    onMutate: () => {
      setStatus("authenticating");
    },
    onSuccess: (token) => {
      setAccessToken(token);
      setStatus("authenticated");
      if (typeof window !== "undefined") {
        window.sessionStorage.setItem(STORAGE_KEY, token);
      }
    },
    onError: (error) => {
      const message = error instanceof Error ? error.message : "Не удалось выполнить авторизацию.";
      setStatus("error", message);
      toast.error("Ошибка авторизации", { description: message });
    },
  });

  useEffect(() => {
    if (!accessToken && status === "idle" && !mutation.isPending && email && password) {
      mutation.mutate();
    }
  }, [accessToken, email, password, status, mutation]);

  return null;
}
