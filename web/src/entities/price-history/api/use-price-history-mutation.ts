import { useMutation, useQueryClient } from "@tanstack/react-query";
import { createPriceHistory, DesktopPriceHistoryPayload } from "@shared/api/desktop";
import { mapPriceHistoryDto } from "../model/mappers";
import { toast } from "sonner";

export function useCreatePriceHistoryMutation(productId: number | null) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: ["price-history-create", productId],
    mutationFn: async (payload: DesktopPriceHistoryPayload) => {
      const dto = await createPriceHistory(payload);
      return mapPriceHistoryDto(dto);
    },
    onSuccess: () => {
      toast.success("Price updated");
      if (productId) {
        queryClient.invalidateQueries({ queryKey: ["price-history", productId] });
      }
    },
    onError: (error) => {
      toast.error("Failed to update price", {
        description: error instanceof Error ? error.message : undefined,
      });
    },
  });
}
