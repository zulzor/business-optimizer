import { useQuery } from "@tanstack/react-query";
import { fetchDesktopHealth } from "@shared/api/desktop";

type Options = {
  enabled?: boolean;
};

export function useDesktopHealthQuery(options?: Options) {
  return useQuery({
    queryKey: ["desktop-health"],
    queryFn: fetchDesktopHealth,
    staleTime: 30_000,
    enabled: options?.enabled ?? true,
  });
}
