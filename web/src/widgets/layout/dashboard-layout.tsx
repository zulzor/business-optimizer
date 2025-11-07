"use client";

import { ReactNode } from "react";
import { Sidebar } from "@widgets/sidebar";
import { AppHeader } from "@widgets/header";
import { useSessionStore } from "@entities/session";
import { useDesktopHealthQuery } from "@entities/status";
import { formatDate } from "@shared/lib/format";

type DashboardLayoutProps = {
  children: ReactNode;
};

export function DashboardLayout({ children }: DashboardLayoutProps) {
  const status = useSessionStore((state) => state.status);
  const error = useSessionStore((state) => state.error);
  const healthQuery = useDesktopHealthQuery({ enabled: status === "authenticated" });

  const backendStatus =
    healthQuery.isLoading || healthQuery.isFetching
      ? "pending"
      : healthQuery.data?.status === "ok"
        ? "connected"
        : "disconnected";

  const lastSyncedAt =
    healthQuery.data?.timestamp && backendStatus === "connected"
      ? formatDate(new Date(healthQuery.data.timestamp))
      : null;

  let content = children;

  if (status === "idle" || status === "authenticating") {
    content = (
      <div className="flex h-full items-center justify-center">
        <div className="flex flex-col items-center gap-4 text-slate-500">
          <span className="h-12 w-12 animate-spin rounded-full border-4 border-slate-300 border-t-brand-500" />
          <p className="text-sm">Авторизуемся и подготавливаем данные…</p>
        </div>
      </div>
    );
  }

  if (status === "error") {
    content = (
      <div className="flex h-full items-center justify-center">
        <div className="max-w-md rounded-2xl border border-rose-200 bg-rose-50 p-6 text-center">
          <h2 className="text-lg font-semibold text-rose-600">Ошибка авторизации</h2>
          <p className="mt-2 text-sm text-rose-500">
            {error ?? "Проверьте dev креды в .env.local и попробуйте обновить страницу."}
          </p>
        </div>
      </div>
    );
  }

  return (
    <div className="flex min-h-screen bg-slate-100">
      <Sidebar />
      <div className="flex flex-1 flex-col">
        <AppHeader
          backendStatus={backendStatus}
          lastSyncedAt={lastSyncedAt}
          onRefresh={status === "authenticated" ? () => healthQuery.refetch() : undefined}
          isRefreshing={healthQuery.isFetching && !healthQuery.isLoading}
        />
        <main className="flex-1 overflow-y-auto p-6">{content}</main>
      </div>
    </div>
  );
}
