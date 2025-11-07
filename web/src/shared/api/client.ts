import axios, { AxiosHeaders } from "axios";
import { API_BASE_URL } from "@shared/config/env";
import { sessionStore } from "@entities/session";

export const apiClient = axios.create({
  baseURL: API_BASE_URL(),
  withCredentials: false,
});

if (process.env.NODE_ENV !== "production") {
  console.log("[api] base URL:", API_BASE_URL());
}
apiClient.interceptors.request.use((config) => {
  const token = sessionStore.getState().accessToken;
  if (token) {
    const headers = AxiosHeaders.from(config.headers ?? {});
    headers.set("Authorization", `Bearer ${token}`);
    config.headers = headers;
  }
  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (process.env.NODE_ENV !== "production") {
      console.error("API error:", error);
    }
    return Promise.reject(error);
  }
);
