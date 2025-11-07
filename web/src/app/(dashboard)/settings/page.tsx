"use client";

import { useMemo } from "react";
import { useDesktopHealthQuery } from "@entities/status";
import { useMutation } from "@tanstack/react-query";
import { syncDesktopData } from "@shared/api/desktop";
import { API_BASE_URL, DEV_EMAIL, DEV_PASSWORD } from "@shared/config/env";
import { formatDate } from "@shared/lib/format";

export default function SettingsPage() {
  const healthQuery = useDesktopHealthQuery();
  const syncMutation = useMutation({
    mutationKey: ["desktop-sync"],
    mutationFn: syncDesktopData,
  });

  const syncResult = syncMutation.data;

  const statusDescription = useMemo(() => {
    if (healthQuery.isLoading) {
      return "Checking backend status…";
    }
    if (healthQuery.error) {
      return healthQuery.error instanceof Error ? healthQuery.error.message : "Backend unavailable";
    }
    if (healthQuery.data?.status === "ok") {
      return `Service ${healthQuery.data.service} · version ${healthQuery.data.version}`;
    }
    return "Unknown status";
  }, [healthQuery.isLoading, healthQuery.error, healthQuery.data]);

  return (
    <div className="space-y-6">
      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
        <h2 className="text-lg font-semibold text-slate-900">Backend connection</h2>
        <p className="mt-2 text-sm text-slate-500">
          {statusDescription}
        </p>
        <button
          type="button"
          onClick={() => healthQuery.refetch()}
          className="mt-4 inline-flex items-center rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-100"
        >
          Refresh status
        </button>
      </section>

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
        <div className="flex items-center justify-between">
          <div>
            <h2 className="text-lg font-semibold text-slate-900">Synchronization</h2>
            <p className="text-sm text-slate-500">
              Triggers `/desktop/sync` and returns counters for current user data.
            </p>
          </div>
          <button
            type="button"
            onClick={() => syncMutation.mutate()}
            disabled={syncMutation.isPending}
            className="inline-flex items-center rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white shadow hover:bg-brand-500 disabled:cursor-wait disabled:opacity-70"
          >
            {syncMutation.isPending ? "Syncing…" : "Run sync"}
          </button>
        </div>
        {syncResult && (
          <div className="mt-4 grid grid-cols-1 gap-3 text-sm text-slate-600 sm:grid-cols-2 md:grid-cols-3">
            {Object.entries(syncResult.statistics).map(([key, value]) => (
              <div key={key} className="rounded-lg border border-slate-200 bg-slate-50 px-3 py-2">
                <p className="text-xs uppercase tracking-wide text-slate-500">{key}</p>
                <p className="text-lg font-semibold text-slate-900">{value}</p>
              </div>
            ))}
            <div className="rounded-lg border border-slate-200 bg-slate-50 px-3 py-2">
              <p className="text-xs uppercase tracking-wide text-slate-500">Last run</p>
              <p className="text-sm text-slate-700">{formatDate(new Date(syncResult.timestamp))}</p>
            </div>
          </div>
        )}
      </section>

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
        <h2 className="text-lg font-semibold text-slate-900">Environment</h2>
        <dl className="mt-4 space-y-2 text-sm text-slate-600">
          <div className="flex flex-col gap-1 sm:flex-row sm:items-center sm:justify-between">
            <dt className="font-medium text-slate-700">API base URL</dt>
            <dd className="font-mono text-slate-500">{API_BASE_URL()}</dd>
          </div>
          <div className="flex flex-col gap-1 sm:flex-row sm:items-center sm:justify-between">
            <dt className="font-medium text-slate-700">Dev email</dt>
            <dd className="font-mono text-slate-500">{DEV_EMAIL() ?? "not set"}</dd>
          </div>
          <div className="flex flex-col gap-1 sm:flex-row sm:items-center sm:justify-between">
            <dt className="font-medium text-slate-700">Dev password</dt>
            <dd className="font-mono text-slate-500">{DEV_PASSWORD() ?? "not set"}</dd>
          </div>
        </dl>
      </section>
    </div>
  );
}
