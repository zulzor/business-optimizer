"use client";

import { ProductFormValues, productFormSchema } from "../model/schema";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useEffect } from "react";

type ProductFormProps = {
  onSubmit: (values: ProductFormValues) => void | Promise<void>;
  defaultValues?: Partial<ProductFormValues>;
  submitLabel?: string;
  isSubmitting?: boolean;
};

export function ProductForm({
  onSubmit,
  defaultValues,
  submitLabel = "Сохранить",
  isSubmitting,
}: ProductFormProps) {
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ProductFormValues>({
    resolver: zodResolver(productFormSchema),
    defaultValues: {
      name: "",
      unit: "",
      coef: 1,
      base_price: 0,
      supplier: "",
      note: "",
      ...defaultValues,
    },
  });

  useEffect(() => {
    if (defaultValues) {
      reset((prev) => ({ ...prev, ...defaultValues }));
    }
  }, [defaultValues, reset]);

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
        <div>
          <label className="block text-sm font-medium text-slate-700">Название</label>
          <input
            type="text"
            {...register("name")}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
            placeholder="Например, Яблоки"
          />
          {errors.name && <p className="mt-1 text-xs text-rose-500">{errors.name.message}</p>}
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Единица измерения</label>
          <input
            type="text"
            {...register("unit")}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
            placeholder="кг, шт, л..."
          />
          {errors.unit && <p className="mt-1 text-xs text-rose-500">{errors.unit.message}</p>}
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Коэффициент</label>
          <input
            type="number"
            step="0.001"
            {...register("coef", { valueAsNumber: true })}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
          {errors.coef && <p className="mt-1 text-xs text-rose-500">{errors.coef.message}</p>}
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Базовая цена</label>
          <input
            type="number"
            step="0.01"
            {...register("base_price", { valueAsNumber: true })}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
          />
          {errors.base_price && (
            <p className="mt-1 text-xs text-rose-500">{errors.base_price.message}</p>
          )}
        </div>
      </div>
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
        <div>
          <label className="block text-sm font-medium text-slate-700">Поставщик</label>
          <input
            type="text"
            {...register("supplier")}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
            placeholder="ООО «Поставщик»"
          />
        </div>
        <div>
          <label className="block text-sm font-medium text-slate-700">Комментарий</label>
          <input
            type="text"
            {...register("note")}
            className="mt-1 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
            placeholder="Дополнительные сведения"
          />
        </div>
      </div>
      <div className="flex justify-end gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className="inline-flex items-center rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white shadow hover:bg-brand-500 disabled:cursor-wait disabled:opacity-70"
        >
          {isSubmitting ? "Сохранение…" : submitLabel}
        </button>
      </div>
    </form>
  );
}
