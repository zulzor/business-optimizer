"use client";

import { useMemo, useState } from "react";
import {
  useExpensesQuery,
  useCreateExpenseMutation,
  useDeleteExpenseMutation,
  useUpdateExpenseMutation,
  type Expense,
} from "@entities/expense";
import { useProductsQuery } from "@entities/product";
import { ExpenseForm, type ExpenseFormValues } from "@features/manage-expense";
import { ExpensesTable } from "@widgets/expenses-table";
import { StatusBanner } from "@shared/ui";

const PRESETS: { label: string; days: number }[] = [
  { label: "Today", days: 1 },
  { label: "7 days", days: 7 },
  { label: "30 days", days: 30 },
];

export default function ExpensesPage() {
  const productsQuery = useProductsQuery();
  const expensesQuery = useExpensesQuery();

  const createMutation = useCreateExpenseMutation();
  const updateMutation = useUpdateExpenseMutation();
  const deleteMutation = useDeleteExpenseMutation();

  const [activePreset, setActivePreset] = useState<number | null>(null);
  const [showForm, setShowForm] = useState(false);
  const [editingExpense, setEditingExpense] = useState<Expense | null>(null);

  const filteredExpenses = useMemo(() => {
    const expenses = expensesQuery.data ?? [];
    if (!activePreset) {
      return expenses;
    }
    const threshold = new Date();
    threshold.setDate(threshold.getDate() - activePreset + 1);
    return expenses.filter((expense) => expense.ts >= threshold);
  }, [expensesQuery.data, activePreset]);

  const message = useMemo(() => {
    if (productsQuery.error) {
      return productsQuery.error instanceof Error ? productsQuery.error.message : "Failed to load products.";
    }
    if (expensesQuery.error) {
      return expensesQuery.error instanceof Error ? expensesQuery.error.message : "Failed to load expenses.";
    }
    return null;
  }, [productsQuery.error, expensesQuery.error]);

  const handleCreate = async (values: ExpenseFormValues) => {
    try {
      await createMutation.mutateAsync({
        product_id: values.product_id,
        qty: values.qty,
        ts: values.ts?.toISOString(),
        unit: values.unit,
        unit_price: values.unit_price,
        coef: values.coef,
        source: values.source,
      });
      setShowForm(false);
    } catch (err) {
      console.error("create expense failed", err);
    }
  };

  const handleDelete = async (expenseId: number) => {
    if (!window.confirm("Delete expense entry?")) {
      return;
    }
    try {
      await deleteMutation.mutateAsync(expenseId);
    } catch (err) {
      console.error("delete expense failed", err);
    }
  };

  const handleEdit = (expense: Expense) => {
    setEditingExpense(expense);
    setShowForm(false);
  };

  const handleUpdate = async (values: ExpenseFormValues) => {
    if (!editingExpense) {
      return;
    }
    try {
      await updateMutation.mutateAsync({
        id: editingExpense.id,
        payload: {
          product_id: values.product_id,
          qty: values.qty,
          ts: values.ts?.toISOString(),
          unit: values.unit,
          unit_price: values.unit_price,
          coef: values.coef,
          source: values.source,
        },
      });
      setEditingExpense(null);
    } catch (err) {
      console.error("update expense failed", err);
    }
  };

  return (
    <div className="space-y-6">
      {message && <StatusBanner tone="danger" message={message} />}

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h2 className="text-lg font-semibold text-slate-900">Quick filters</h2>
            <p className="text-sm text-slate-500">Select preset to filter by date.</p>
          </div>
          <div className="flex gap-2">
            {PRESETS.map((preset) => (
              <button
                key={preset.days}
                type="button"
                onClick={() => setActivePreset(preset.days)}
                className={`rounded-full px-4 py-2 text-sm ${
                  activePreset === preset.days
                    ? "bg-brand-600 text-white"
                    : "border border-slate-200 bg-white text-slate-700 hover:bg-slate-100"
                }`}
              >
                {preset.label}
              </button>
            ))}
            <button
              type="button"
              onClick={() => setActivePreset(null)}
              className="rounded-full border border-slate-200 bg-white px-4 py-2 text-sm text-slate-700 hover:bg-slate-100"
            >
              Clear
            </button>
          </div>
        </div>
      </section>

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
        <div className="flex items-center justify-between">
          <div>
            <h2 className="text-lg font-semibold text-slate-900">New expense</h2>
            <p className="text-sm text-slate-500">Fill the form and save the record.</p>
          </div>
          <button
            type="button"
            onClick={() => setShowForm((prev) => !prev)}
            className="inline-flex items-center rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-100"
          >
            {showForm ? "Hide form" : "Add expense"}
          </button>
        </div>
        {showForm && productsQuery.data && productsQuery.data.length > 0 ? (
          <div className="mt-6">
            <ExpenseForm
              products={productsQuery.data}
              isSubmitting={createMutation.isPending}
              onSubmit={handleCreate}
            />
          </div>
        ) : showForm ? (
          <p className="mt-4 text-sm text-amber-600">Add at least one product before logging expenses.</p>
        ) : null}
      </section>

      {editingExpense && productsQuery.data ? (
        <section className="rounded-2xl border border-brand-200 bg-white p-6 shadow-sm">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold text-slate-900">Edit expense</h2>
            <button
              type="button"
              onClick={() => setEditingExpense(null)}
              className="text-sm text-brand-600 hover:text-brand-500"
            >
              Close
            </button>
          </div>
          <div className="mt-4">
            <ExpenseForm
              products={productsQuery.data}
              defaultValues={{
                product_id: editingExpense.productId,
                ts: editingExpense.ts,
                qty: editingExpense.qty,
                unit: editingExpense.unit,
                unit_price: editingExpense.unitPrice,
                coef: editingExpense.coef,
                source: editingExpense.source,
              }}
              isSubmitting={updateMutation.isPending}
              submitLabel="Save changes"
              onSubmit={handleUpdate}
            />
          </div>
        </section>
      ) : null}

      <ExpensesTable
        expenses={filteredExpenses}
        products={productsQuery.data ?? []}
        isLoading={expensesQuery.isLoading || expensesQuery.isFetching}
        onRefresh={() => expensesQuery.refetch()}
        onEdit={handleEdit}
        onDelete={(expense) => handleDelete(expense.id)}
      />
    </div>
  );
}
