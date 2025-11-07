"use client";

import { useMemo } from "react";
import { cn } from "@shared/lib/cn";
import { BoltIcon, ServerIcon } from "@heroicons/react/24/outline";

type AppHeaderProps = {
  lastSyncedAt?: string | null;
  backendStatus?: "connected" | "disconnected" | "pending";
  onRefresh?: () => void;
  isRefreshing?: boolean;
};

const STATUS_LABEL: Record<Exclude<AppHeaderProps["backendStatus"], undefined>, string> = {
  connected: "Backend подключен",
  disconnected: "Backend недоступен",
  pending: "Проверка подключения…",
};

export function AppHeader({
  lastSyncedAt,
  backendStatus = "pending",
  onRefresh,
  isRefreshing,
}: AppHeaderProps) {
  const statusColor = useMemo(() => {
    switch (backendStatus) {
      case "connected":
        return "bg-emerald-500";
      case "disconnected":
        return "bg-rose-500";
      default:
        return "bg-amber-400";
    }
  }, [backendStatus]);

  return (
    <header className="flex h-16 items-center justify-between border-b border-slate-200 bg-white px-6">
      <div>
        <h1 className="text-lg font-semibold text-slate-900">BizOptimizer — веб-панель</h1>
        <p className="text-sm text-slate-500">
          Управляйте расходами, продуктами и аналитикой прямо из браузера.
        </p>
      </div>
      <div className="flex items-center gap-6">
        <div className="flex items-center gap-2">
          <span className={cn("h-2.5 w-2.5 rounded-full", statusColor)} />
          <span className="text-sm text-slate-600">{STATUS_LABEL[backendStatus]}</span>
        </div>
        <div className="hidden items-center gap-2 rounded-lg border border-slate-200 bg-slate-50 px-3 py-2 text-xs text-slate-500 sm:flex">
          <BoltIcon className="h-4 w-4" />
          <span>Последняя синхронизация:</span>
          <span className="font-medium text-slate-700">
            {lastSyncedAt ?? "данные не получены"}
          </span>
        </div>
        {onRefresh ? (
          <button
            type="button"
            onClick={onRefresh}
            disabled={isRefreshing}
            className={cn(
              "inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-100",
              isRefreshing && "cursor-wait opacity-70"
            )}
          >
            <ServerIcon className="h-4 w-4" />
            {isRefreshing ? "Обновляем…" : "Обновить статусы"}
          </button>
        ) : null}
      </div>
    </header>
  );
}
