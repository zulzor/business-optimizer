"use client";

import { Product } from "@entities/product";
import { useForm, useWatch } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { expenseFormSchema, type ExpenseFormValues } from "../model/schema";

type ExpenseFormProps = {
  products: Product[];
  defaultValues?: Partial<ExpenseFormValues>;
  isSubmitting?: boolean;
  submitLabel?: string;
  onSubmit: (values: ExpenseFormValues) => void | Promise<void>;
};

export function ExpenseForm({ products, defaultValues, isSubmitting, submitLabel = "Save", onSubmit }: ExpenseFormProps) {
  const {
    register,
    handleSubmit,
    control,
    formState: { errors },
  } = useForm<ExpenseFormValues>({
    resolver: zodResolver(expenseFormSchema),
    defaultValues: {
      product_id: products[0]?.id ?? 0,
      qty: 1,
      ts: new Date(),
      ...defaultValues,
    },
  });

  const productId = useWatch({ control, name: "product_id" });
  const selectedProduct = products.find((p) => p.id === productId);

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
        <div>
          <label className="block text-sm font-medium text-slate-700">Product</label>
          <select
            {...register("product_id", { valueAsNumber: true })}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          >
            {products.map((product) => (
              <option key={product.id} value={product.id}>
                {product.name}
              </option>
            ))}
          </select>
          {errors.product_id && <p className="mt-1 text-xs text-rose-500">{errors.product_id.message}</p>}
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Date & time</label>
          <input
            type="datetime-local"
            {...register("ts", {
              setValueAs: (value) => (value ? new Date(value) : undefined),
            })}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
            defaultValue={(defaultValues?.ts ?? new Date()).toISOString().slice(0, 16)}
          />
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Quantity</label>
          <input
            type="number"
            step="0.001"
            {...register("qty", { valueAsNumber: true })}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
          {errors.qty && <p className="mt-1 text-xs text-rose-500">{errors.qty.message}</p>}
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Unit</label>
          <input
            type="text"
            {...register("unit")}
            defaultValue={defaultValues?.unit ?? selectedProduct?.unit ?? ""}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Price</label>
          <input
            type="number"
            step="0.01"
            {...register("unit_price", { valueAsNumber: true })}
            defaultValue={defaultValues?.unit_price ?? selectedProduct?.basePrice ?? 0}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Coefficient</label>
          <input
            type="number"
            step="0.001"
            {...register("coef", { valueAsNumber: true })}
            defaultValue={defaultValues?.coef ?? selectedProduct?.coef ?? 1}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
        </div>
      </div>
      <div className="flex justify-end gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className="inline-flex items-center rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white shadow hover:bg-brand-500 disabled:cursor-wait disabled:opacity-70"
        >
          {isSubmitting ? "Saving…" : submitLabel}
        </button>
      </div>
    </form>
  );
}
