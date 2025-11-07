import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  createExpense as apiCreateExpense,
  updateExpense as apiUpdateExpense,
  deleteExpense as apiDeleteExpense,
  DesktopExpensePayload,
} from "@shared/api/desktop";
import { mapExpenseDto } from "../model/mappers";
import { toast } from "sonner";

const KEY = ["expenses"];

export function useCreateExpenseMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationKey: ["expense-create"],
    mutationFn: async (payload: DesktopExpensePayload) => {
      const dto = await apiCreateExpense(payload);
      return mapExpenseDto(dto);
    },
    onSuccess: () => {
      toast.success("Expense saved");
      queryClient.invalidateQueries({ queryKey: KEY });
    },
    onError: (error) => {
      toast.error("Failed to save expense", {
        description: error instanceof Error ? error.message : undefined,
      });
    },
  });
}

export function useUpdateExpenseMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationKey: ["expense-update"],
    mutationFn: async ({ id, payload }: { id: number; payload: DesktopExpensePayload }) => {
      const dto = await apiUpdateExpense(id, payload);
      return mapExpenseDto(dto);
    },
    onSuccess: () => {
      toast.success("Expense updated");
      queryClient.invalidateQueries({ queryKey: KEY });
    },
    onError: (error) => {
      toast.error("Failed to update expense", {
        description: error instanceof Error ? error.message : undefined,
      });
    },
  });
}

export function useDeleteExpenseMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationKey: ["expense-delete"],
    mutationFn: async (id: number) => apiDeleteExpense(id),
    onSuccess: () => {
      toast.success("Expense deleted");
      queryClient.invalidateQueries({ queryKey: KEY });
    },
    onError: (error) => {
      toast.error("Failed to delete expense", {
        description: error instanceof Error ? error.message : undefined,
      });
    },
  });
}
