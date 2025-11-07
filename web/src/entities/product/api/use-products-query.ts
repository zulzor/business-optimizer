import { useQuery } from "@tanstack/react-query";
import { fetchProducts } from "@shared/api/desktop";
import { mapProductDto } from "../model/mappers";
import { Product } from "../model/types";
import { useSessionStore } from "@entities/session";

export function useProductsQuery() {
  const status = useSessionStore((state) => state.status);

  return useQuery<Product[]>({
    queryKey: ["products"],
    enabled: status === "authenticated",
    queryFn: async () => {
      const data = await fetchProducts();
      return data.map(mapProductDto);
    },
  });
}
