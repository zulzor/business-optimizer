import { useQuery } from "@tanstack/react-query";
import { fetchPriceHistory } from "@shared/api/desktop";
import { mapPriceHistoryDto } from "../model/mappers";
import { PriceHistoryEntry } from "../model/types";
import { useSessionStore } from "@entities/session";

export function usePriceHistoryQuery(productId: number | null) {
  const status = useSessionStore((state) => state.status);

  return useQuery<PriceHistoryEntry[]>({
    queryKey: ["price-history", productId],
    enabled: status === "authenticated" && Boolean(productId),
    queryFn: async () => {
      if (!productId) {
        return [];
      }
      const data = await fetchPriceHistory(productId);
      return data.map(mapPriceHistoryDto);
    },
  });
}
