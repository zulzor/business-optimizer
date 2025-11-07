import { apiClient } from "./client";

export type DesktopProductDto = {
  id: number;
  owner_id: number;
  name: string;
  unit: string;
  coef: number;
  base_price: number;
  supplier?: string | null;
  note?: string | null;
  updated_at: string;
};

export type DesktopProductPayload = {
  name: string;
  unit: string;
  coef: number;
  base_price: number;
  supplier?: string | null;
  note?: string | null;
};

export async function fetchProducts() {
  const { data } = await apiClient.get<DesktopProductDto[]>("/desktop/products");
  return data;
}

export async function createProduct(payload: DesktopProductPayload) {
  const { data } = await apiClient.post<DesktopProductDto>("/desktop/products", payload);
  return data;
}

export async function updateProduct(id: number, payload: DesktopProductPayload) {
  const { data } = await apiClient.put<DesktopProductDto>(`/desktop/products/${id}`, payload);
  return data;
}

export async function deleteProduct(id: number) {
  await apiClient.delete(`/desktop/products/${id}`);
}

export type DesktopExpenseDto = {
  id: number;
  owner_id: number;
  product_id: number;
  ts: string;
  qty: number;
  unit: string;
  unit_price: number;
  coef: number;
  total: number;
  source: string;
  updated_at: string;
  is_deleted: boolean;
  deleted_at: string | null;
};

export type DesktopExpensePayload = {
  product_id: number;
  qty: number;
  ts?: string;
  unit?: string;
  unit_price?: number;
  coef?: number;
  source?: string;
};

export async function fetchExpenses(params?: { includeDeleted?: boolean; updatedAfter?: string }) {
  const { data } = await apiClient.get<DesktopExpenseDto[]>("/desktop/expenses", {
    params: {
      include_deleted: params?.includeDeleted ?? false,
      updated_after: params?.updatedAfter,
    },
  });
  return data;
}

export async function createExpense(payload: DesktopExpensePayload) {
  const { data } = await apiClient.post<DesktopExpenseDto>("/desktop/expenses", payload);
  return data;
}

export async function updateExpense(id: number, payload: DesktopExpensePayload) {
  const { data } = await apiClient.put<DesktopExpenseDto>(`/desktop/expenses/${id}`, payload);
  return data;
}

export async function deleteExpense(id: number) {
  await apiClient.delete(`/desktop/expenses/${id}`);
}

export async function restoreExpense(id: number) {
  const { data } = await apiClient.post<DesktopExpenseDto>(`/desktop/expenses/${id}/restore`);
  return data;
}

export async function purgeExpense(id: number) {
  await apiClient.delete(`/desktop/expenses/${id}/purge`);
}

export type DesktopPriceHistoryDto = {
  id: number;
  owner_id: number;
  product_id: number;
  old_price: number | null;
  new_price: number;
  old_coef: number | null;
  new_coef: number;
  source: string;
  changed_at: string;
};

export type DesktopPriceHistoryPayload = {
  product_id: number;
  new_price: number;
  new_coef?: number;
  old_price?: number | null;
  old_coef?: number | null;
  source?: string;
  changed_at?: string;
};

export async function fetchPriceHistory(productId: number) {
  const { data } = await apiClient.get<DesktopPriceHistoryDto[]>(`/desktop/price-history/${productId}`);
  return data;
}

export async function createPriceHistory(payload: DesktopPriceHistoryPayload) {
  const { data } = await apiClient.post<DesktopPriceHistoryDto>("/desktop/price-history", payload);
  return data;
}

export type DesktopSyncResponse = {
  status: string;
  message: string;
  timestamp: string;
  statistics: {
    products: number;
    expenses: number;
    categories: number;
    ingredients: number;
    price_history: number;
  };
};

export async function syncDesktopData() {
  const { data } = await apiClient.post<DesktopSyncResponse>("/desktop/sync");
  return data;
}

export type DesktopHealthDto = {
  status: string;
  service: string;
  timestamp: string;
  version: string;
};

export async function fetchDesktopHealth() {
  const { data } = await apiClient.get<DesktopHealthDto>("/desktop/health");
  return data;
}
