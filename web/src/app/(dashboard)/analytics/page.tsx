"use client";

import { useMemo } from "react";
import { useExpensesQuery } from "@entities/expense";
import { useProductsQuery } from "@entities/product";
import { AnalyticsCharts, type ChartMode } from "@widgets/analytics";
import { useLocalStorageState } from "@shared/lib/use-local-storage";
import { formatCurrency } from "@shared/lib/format";
import { StatusBanner } from "@shared/ui";

export default function AnalyticsPage() {
  const productsQuery = useProductsQuery();
  const expensesQuery = useExpensesQuery();
  const [mode, setMode] = useLocalStorageState<ChartMode>("analytics_chart_mode", "pie");

  const { slices, total, trend } = useMemo(() => {
    const expenses = expensesQuery.data ?? [];
    const products = new Map(productsQuery.data?.map((product) => [product.id, product.name]));

    const byProduct = new Map<string, number>();
    const byDate = new Map<string, number>();
    let totalValue = 0;

    expenses.forEach((expense) => {
      const name = products.get(expense.productId) ?? `#${expense.productId}`;
      byProduct.set(name, (byProduct.get(name) ?? 0) + expense.total);

      const dateKey = expense.ts.toISOString().slice(0, 10);
      byDate.set(dateKey, (byDate.get(dateKey) ?? 0) + expense.total);

      totalValue += expense.total;
    });

    const slices = Array.from(byProduct.entries()).map(([name, value]) => ({ name, value }));
    const trend = Array.from(byDate.entries())
      .sort(([a], [b]) => a.localeCompare(b))
      .map(([date, value]) => ({ date, value }));

    return { slices, trend, total: totalValue };
  }, [expensesQuery.data, productsQuery.data]);

  const message = useMemo(() => {
    if (productsQuery.error || expensesQuery.error) {
      const error = (productsQuery.error ?? expensesQuery.error) as Error;
      return error?.message ?? "Failed to load data.";
    }
    return null;
  }, [productsQuery.error, expensesQuery.error]);

  return (
    <div className="space-y-6">
      {message && <StatusBanner tone="danger" message={message} />}

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h2 className="text-lg font-semibold text-slate-900">Total expenses</h2>
            <p className="text-sm text-slate-500">
              {expensesQuery.isLoading ? "Loading…" : formatCurrency(total)}
            </p>
          </div>
          <div className="flex gap-2">
            <button
              type="button"
              onClick={() => setMode("pie")}
              className={`rounded-full px-4 py-2 text-sm ${
                mode === "pie"
                  ? "bg-brand-600 text-white"
                  : "border border-slate-200 bg-white text-slate-700 hover:bg-slate-100"
              }`}
            >
              Pie
            </button>
            <button
              type="button"
              onClick={() => setMode("columns")}
              className={`rounded-full px-4 py-2 text-sm ${
                mode === "columns"
                  ? "bg-brand-600 text-white"
                  : "border border-slate-200 bg-white text-slate-700 hover:bg-slate-100"
              }`}
            >
              Columns
            </button>
            <button
              type="button"
              onClick={() => setMode("trend")}
              className={`rounded-full px-4 py-2 text-sm ${
                mode === "trend"
                  ? "bg-brand-600 text-white"
                  : "border border-slate-200 bg-white text-slate-700 hover:bg-slate-100"
              }`}
            >
              Trend
            </button>
          </div>
        </div>
        <div className="mt-6 h-[340px]">
          <AnalyticsCharts mode={mode} slices={slices} trend={trend} />
        </div>
      </section>
    </div>
  );
}
