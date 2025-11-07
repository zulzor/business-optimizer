import { useQuery } from "@tanstack/react-query";
import { fetchExpenses } from "@shared/api/desktop";
import { mapExpenseDto } from "../model/mappers";
import { Expense } from "../model/types";
import { useSessionStore } from "@entities/session";

export function useExpensesQuery() {
  const status = useSessionStore((state) => state.status);

  return useQuery<Expense[]>({
    queryKey: ["expenses"],
    enabled: status === "authenticated",
    queryFn: async () => {
      const data = await fetchExpenses();
      return data.map(mapExpenseDto);
    },
  });
}

