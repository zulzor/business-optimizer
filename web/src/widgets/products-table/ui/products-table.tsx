"use client";

import { Product } from "@entities/product";
import { formatCurrency, formatDate } from "@shared/lib/format";
import { cn } from "@shared/lib/cn";

type ProductsTableProps = {
  products: Product[];
  isLoading?: boolean;
  onRefresh?: () => void;
  onEdit?: (product: Product) => void;
  onDelete?: (product: Product) => void;
};

export function ProductsTable({
  products,
  isLoading,
  onRefresh,
  onEdit,
  onDelete,
}: ProductsTableProps) {
  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h2 className="text-xl font-semibold text-slate-900">Каталог продуктов</h2>
          <p className="text-sm text-slate-500">
            Всего позиций: <span className="font-medium text-slate-700">{products.length}</span>
          </p>
        </div>
        <button
          type="button"
          onClick={onRefresh}
          disabled={isLoading}
          className={cn(
            "inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-100",
            isLoading && "cursor-wait opacity-70"
          )}
        >
          {isLoading ? "Обновление…" : "Обновить"}
        </button>
      </div>
      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow">
        <table className="min-w-full divide-y divide-slate-200">
          <thead className="bg-slate-50">
            <tr className="text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
              <th className="px-4 py-3">Название</th>
              <th className="px-4 py-3">Ед.</th>
              <th className="px-4 py-3">Коэф.</th>
              <th className="px-4 py-3">Цена</th>
              <th className="px-4 py-3">Поставщик</th>
              <th className="px-4 py-3">Комментарий</th>
              <th className="px-4 py-3">Обновлено</th>
              {(onEdit || onDelete) && <th className="px-4 py-3 text-right">Действия</th>}
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100 text-sm text-slate-700">
            {products.map((product) => (
              <tr key={product.id} className="hover:bg-slate-50">
                <td className="px-4 py-3 font-medium text-slate-900">{product.name}</td>
                <td className="px-4 py-3">{product.unit}</td>
                <td className="px-4 py-3">{product.coef.toFixed(3)}</td>
                <td className="px-4 py-3 font-medium text-slate-900">
                  {formatCurrency(product.basePrice)}
                </td>
                <td className="px-4 py-3 text-slate-500">{product.supplier ?? "—"}</td>
                <td className="px-4 py-3 text-slate-500">{product.note ?? "—"}</td>
                <td className="px-4 py-3 text-slate-500">{formatDate(product.updatedAt)}</td>
                {(onEdit || onDelete) && (
                  <td className="px-4 py-3 text-right">
                    <div className="flex justify-end gap-2">
                      {onEdit && (
                        <button
                          type="button"
                          onClick={() => onEdit(product)}
                          className="text-sm font-medium text-brand-600 hover:text-brand-500"
                        >
                          Изменить
                        </button>
                      )}
                      {onDelete && (
                        <button
                          type="button"
                          onClick={() => onDelete(product)}
                          className="text-sm text-rose-600 hover:text-rose-500"
                        >
                          Удалить
                        </button>
                      )}
                    </div>
                  </td>
                )}
              </tr>
            ))}
            {products.length === 0 && !isLoading && (
              <tr>
                <td
                  colSpan={onEdit || onDelete ? 8 : 7}
                  className="px-4 py-8 text-center text-sm text-slate-500"
                >
                  Список продуктов пуст. Добавьте позиции в каталоге desktop-приложения.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
