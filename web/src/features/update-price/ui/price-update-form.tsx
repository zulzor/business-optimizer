"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { priceUpdateSchema, type PriceUpdateFormValues } from "../model/schema";

type PriceUpdateFormProps = {
  defaultPrice: number;
  defaultCoef: number;
  isSubmitting?: boolean;
  onSubmit: (values: PriceUpdateFormValues) => void | Promise<void>;
};

export function PriceUpdateForm({ defaultPrice, defaultCoef, isSubmitting, onSubmit }: PriceUpdateFormProps) {
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<PriceUpdateFormValues>({
    resolver: zodResolver(priceUpdateSchema),
    defaultValues: {
      new_price: defaultPrice,
      new_coef: defaultCoef,
      source: "web",
    },
  });

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
      <div className="grid grid-cols-1 gap-4 md:grid-cols-3">
        <div>
          <label className="block text-sm font-medium text-slate-700">New price</label>
          <input
            type="number"
            step="0.01"
            {...register("new_price", { valueAsNumber: true })}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
          {errors.new_price && <p className="mt-1 text-xs text-rose-500">{errors.new_price.message}</p>}
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">New coefficient</label>
          <input
            type="number"
            step="0.001"
            {...register("new_coef", { valueAsNumber: true })}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
          {errors.new_coef && <p className="mt-1 text-xs text-rose-500">{errors.new_coef.message}</p>}
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Source</label>
          <input
            type="text"
            {...register("source")}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
        </div>
      </div>
      <div className="flex justify-end">
        <button
          type="submit"
          disabled={isSubmitting}
          className="inline-flex items-center rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white shadow hover:bg-brand-500 disabled:cursor-wait disabled:opacity-70"
        >
          {isSubmitting ? "Saving…" : "Update price"}
        </button>
      </div>
    </form>
  );
}
