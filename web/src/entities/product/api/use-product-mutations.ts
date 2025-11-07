import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  createProduct as apiCreateProduct,
  updateProduct as apiUpdateProduct,
  deleteProduct as apiDeleteProduct,
  DesktopProductPayload,
} from "@shared/api/desktop";
import { mapProductDto } from "../model/mappers";
import { toast } from "sonner";

const PRODUCTS_QUERY_KEY = ["products"];

export function useCreateProductMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: ["product-create"],
    mutationFn: async (payload: DesktopProductPayload) => {
      const dto = await apiCreateProduct(payload);
      return mapProductDto(dto);
    },
    onSuccess: () => {
      toast.success("Продукт добавлен");
      queryClient.invalidateQueries({ queryKey: PRODUCTS_QUERY_KEY });
    },
    onError: (error) => {
      toast.error("Не удалось добавить продукт", {
        description: error instanceof Error ? error.message : undefined,
      });
    },
  });
}

export function useUpdateProductMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: ["product-update"],
    mutationFn: async ({ id, payload }: { id: number; payload: DesktopProductPayload }) => {
      const dto = await apiUpdateProduct(id, payload);
      return mapProductDto(dto);
    },
    onSuccess: () => {
      toast.success("Продукт обновлён");
      queryClient.invalidateQueries({ queryKey: PRODUCTS_QUERY_KEY });
    },
    onError: (error) => {
      toast.error("Не удалось обновить продукт", {
        description: error instanceof Error ? error.message : undefined,
      });
    },
  });
}

export function useDeleteProductMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: ["product-delete"],
    mutationFn: async (id: number) => apiDeleteProduct(id),
    onSuccess: () => {
      toast.success("Продукт удалён");
      queryClient.invalidateQueries({ queryKey: PRODUCTS_QUERY_KEY });
    },
    onError: (error) => {
      toast.error("Не удалось удалить продукт", {
        description: error instanceof Error ? error.message : undefined,
      });
    },
  });
}
