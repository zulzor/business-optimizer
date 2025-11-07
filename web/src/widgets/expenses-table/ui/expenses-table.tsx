import { Expense } from "@entities/expense";
import { Product } from "@entities/product";
import { formatCurrency, formatDate } from "@shared/lib/format";
import { cn } from "@shared/lib/cn";

export type ExpensesTableProps = {
  expenses: Expense[];
  products: Product[];
  isLoading?: boolean;
  onRefresh?: () => void;
  onDelete?: (expense: Expense) => void;
  onEdit?: (expense: Expense) => void;
};

export function ExpensesTable({
  expenses,
  products,
  isLoading,
  onRefresh,
  onDelete,
  onEdit,
}: ExpensesTableProps) {
  const productMap = new Map(products.map((product) => [product.id, product.name]));

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h2 className="text-xl font-semibold text-slate-900">Журнал расходов</h2>
          <p className="text-sm text-slate-500">
            Всего записей: <span className="font-medium text-slate-700">{expenses.length}</span>
          </p>
        </div>
        <button
          type="button"
          onClick={onRefresh}
          disabled={isLoading}
          className={cn(
            "inline-flex items-center rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-100",
            isLoading && "cursor-wait opacity-70"
          )}
        >
          {isLoading ? "Обновляем…" : "Обновить"}
        </button>
      </div>
      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow">
        <table className="min-w-full divide-y divide-slate-200">
          <thead className="bg-slate-50">
            <tr className="text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
              <th className="px-4 py-3">Дата</th>
              <th className="px-4 py-3">Продукт</th>
              <th className="px-4 py-3">Кол-во</th>
              <th className="px-4 py-3">Ед.</th>
              <th className="px-4 py-3">Коэф.</th>
              <th className="px-4 py-3">Цена</th>
              <th className="px-4 py-3">Сумма</th>
              <th className="px-4 py-3">Источник</th>
              {(onDelete || onEdit) && <th className="px-4 py-3 text-right">Действия</th>}
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100 text-sm text-slate-700">
            {expenses.map((expense) => (
              <tr key={expense.id} className="hover:bg-slate-50">
                <td className="px-4 py-3 text-slate-500">{formatDate(expense.ts)}</td>
                <td className="px-4 py-3 font-medium text-slate-900">
                  {productMap.get(expense.productId) ?? `#${expense.productId}`}
                </td>
                <td className="px-4 py-3">{expense.qty.toFixed(3)}</td>
                <td className="px-4 py-3">{expense.unit}</td>
                <td className="px-4 py-3">{expense.coef.toFixed(3)}</td>
                <td className="px-4 py-3">{formatCurrency(expense.unitPrice)}</td>
                <td className="px-4 py-3 font-medium text-slate-900">{formatCurrency(expense.total)}</td>
                <td className="px-4 py-3 text-slate-500">{expense.source}</td>
                {(onDelete || onEdit) && (
                  <td className="px-4 py-3 text-right">
                    <div className="flex items-center justify-end gap-3">
                      {onEdit ? (
                        <button
                          type="button"
                          onClick={() => onEdit(expense)}
                          className="text-sm text-brand-600 hover:text-brand-500"
                        >
                          Изменить
                        </button>
                      ) : null}
                      {onDelete ? (
                        <button
                          type="button"
                          onClick={() => onDelete(expense)}
                          className="text-sm text-rose-600 hover:text-rose-500"
                        >
                          Удалить
                        </button>
                      ) : null}
                    </div>
                  </td>
                )}
              </tr>
            ))}
            {expenses.length === 0 && !isLoading && (
              <tr>
                <td
                  colSpan={onDelete || onEdit ? 9 : 8}
                  className="px-4 py-8 text-center text-sm text-slate-500"
                >
                  Записей не найдено. Добавьте расход или настройте фильтры.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
