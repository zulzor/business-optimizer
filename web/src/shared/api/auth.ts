import { apiClient } from "./client";

type LoginResponse = {
  access_token: string;
  token_type: string;
};

type LoginParams = {
  username: string;
  password: string;
};

export async function loginWithPassword({ username, password }: LoginParams) {
  const params = new URLSearchParams();
  params.append("username", username);
  params.append("password", password);

  const { data } = await apiClient.post<LoginResponse>("/auth/login", params, {
    headers: { "Content-Type": "application/x-www-form-urlencoded" },
  });
  return data;
}
