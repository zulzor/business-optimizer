"use client";

import { useMemo, useState } from "react";
import { useProductsQuery } from "@entities/product";
import {
  usePriceHistoryQuery,
  useCreatePriceHistoryMutation,
} from "@entities/price-history";
import { PriceUpdateForm } from "@features/update-price";
import { PriceHistoryList } from "@widgets/price-history";
import { formatCurrency } from "@shared/lib/format";
import { StatusBanner } from "@shared/ui";

export default function PriceHistoryPage() {
  const productsQuery = useProductsQuery();
  const [productId, setProductId] = useState<number | null>(null);

  const selectedProduct = useMemo(() => {
    if (!productsQuery.data || productsQuery.data.length === 0) {
      return null;
    }
    const id = productId ?? productsQuery.data[0].id;
    return productsQuery.data.find((product) => product.id === id) ?? null;
  }, [productId, productsQuery.data]);

  const historyQuery = usePriceHistoryQuery(selectedProduct?.id ?? null);
  const mutation = useCreatePriceHistoryMutation(selectedProduct?.id ?? null);

  const message = useMemo(() => {
    if (productsQuery.error) {
      return {
        tone: "danger" as const,
        text: productsQuery.error instanceof Error ? productsQuery.error.message : "Failed to load products.",
      };
    }
    if (productsQuery.data && productsQuery.data.length === 0) {
      return {
        tone: "warning" as const,
        text: "Catalog is empty. Add products before updating prices.",
      };
    }
    return null;
  }, [productsQuery.error, productsQuery.data]);

  const handleSubmit = async (values: { new_price: number; new_coef?: number; source?: string }) => {
    if (!selectedProduct) {
      return;
    }
    await mutation.mutateAsync({
      product_id: selectedProduct.id,
      new_price: values.new_price,
      new_coef: values.new_coef,
      source: values.source,
      old_price: selectedProduct.basePrice,
      old_coef: selectedProduct.coef,
    });
    historyQuery.refetch();
  };

  return (
    <div className="space-y-6">
      {message && <StatusBanner tone={message.tone} message={message.text} />}

      {productsQuery.data && productsQuery.data.length > 0 && selectedProduct && (
        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
          <div className="flex flex-wrap items-end justify-between gap-4">
            <div>
              <h2 className="text-lg font-semibold text-slate-900">Product</h2>
              <p className="text-sm text-slate-500">Current price {formatCurrency(selectedProduct.basePrice)}</p>
            </div>
            <select
              value={selectedProduct.id}
              onChange={(event) => setProductId(Number(event.target.value))}
              className="rounded-lg border border-slate-200 px-3 py-2 text-sm shadow-sm focus:border-brand-500 focus:outline-none focus:ring-2 focus:ring-brand-200"
            >
              {productsQuery.data.map((product) => (
                <option key={product.id} value={product.id}>
                  {product.name}
                </option>
              ))}
            </select>
          </div>
          <div className="mt-6">
            <PriceUpdateForm
              defaultPrice={selectedProduct.basePrice}
              defaultCoef={selectedProduct.coef}
              isSubmitting={mutation.isPending}
              onSubmit={handleSubmit}
            />
          </div>
        </section>
      )}

      <PriceHistoryList entries={historyQuery.data ?? []} />
    </div>
  );
}
