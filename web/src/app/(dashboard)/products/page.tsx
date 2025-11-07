"use client";

import { useMemo, useState } from "react";
import { ProductsTable } from "@widgets/products-table";
import {
  useProductsQuery,
  useCreateProductMutation,
  useUpdateProductMutation,
  useDeleteProductMutation,
  type Product,
} from "@entities/product";
import { ProductForm, type ProductFormValues } from "@features/manage-product";
import { StatusBanner } from "@shared/ui";

export default function ProductsPage() {
  const {
    data: products = [],
    isLoading,
    isFetching,
    error: queryError,
    refetch,
  } = useProductsQuery();

  const createMutation = useCreateProductMutation();
  const updateMutation = useUpdateProductMutation();
  const deleteMutation = useDeleteProductMutation();

  const [isCreateOpen, setCreateOpen] = useState(false);
  const [editingProduct, setEditingProduct] = useState<Product | null>(null);

  const message = useMemo(() => {
    if (queryError) {
      return queryError instanceof Error ? queryError.message : "Failed to load products.";
    }
    return null;
  }, [queryError]);

  const handleCreate = async (values: ProductFormValues) => {
    try {
      await createMutation.mutateAsync({
        name: values.name,
        unit: values.unit,
        coef: values.coef,
        base_price: values.base_price,
        supplier: values.supplier || null,
        note: values.note || null,
      });
      setCreateOpen(false);
    } catch (err) {
      console.error("create product failed", err);
    }
  };

  const handleUpdate = async (product: Product, values: ProductFormValues) => {
    try {
      await updateMutation.mutateAsync({
        id: product.id,
        payload: {
          name: values.name,
          unit: values.unit,
          coef: values.coef,
          base_price: values.base_price,
          supplier: values.supplier || null,
          note: values.note || null,
        },
      });
      setEditingProduct(null);
    } catch (err) {
      console.error("update product failed", err);
    }
  };

  const handleDelete = async (product: Product) => {
    if (!window.confirm(`Delete product "${product.name}"?`)) {
      return;
    }
    try {
      await deleteMutation.mutateAsync(product.id);
    } catch (err) {
      console.error("delete product failed", err);
    }
  };

  return (
    <div className="space-y-6">
      {message && <StatusBanner tone="danger" message={message} />}

      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
        <div className="flex items-center justify-between">
          <div>
            <h2 className="text-lg font-semibold text-slate-900">Create product</h2>
            <p className="text-sm text-slate-500">Provide name, unit, coefficient and base price.</p>
          </div>
          <button
            type="button"
            onClick={() => setCreateOpen((prev) => !prev)}
            className="inline-flex items-center rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-100"
          >
            {isCreateOpen ? "Hide form" : "Add product"}
          </button>
        </div>
        {isCreateOpen && (
          <div className="mt-6">
            <ProductForm
              onSubmit={handleCreate}
              isSubmitting={createMutation.isPending}
              submitLabel="Create"
              defaultValues={{ coef: 1, base_price: 0 }}
            />
          </div>
        )}
      </section>

      {editingProduct && (
        <section className="rounded-2xl border border-brand-200 bg-white p-6 shadow-sm">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold text-slate-900">Edit: {editingProduct.name}</h2>
            <button
              type="button"
              onClick={() => setEditingProduct(null)}
              className="text-sm text-brand-600 hover:text-brand-500"
            >
              Close
            </button>
          </div>
          <div className="mt-4">
            <ProductForm
              defaultValues={{
                name: editingProduct.name,
                unit: editingProduct.unit,
                coef: editingProduct.coef,
                base_price: editingProduct.basePrice,
                supplier: editingProduct.supplier ?? "",
                note: editingProduct.note ?? "",
              }}
              onSubmit={(values) => handleUpdate(editingProduct, values)}
              submitLabel="Save changes"
              isSubmitting={updateMutation.isPending}
            />
          </div>
        </section>
      )}

      <ProductsTable
        products={products}
        isLoading={isLoading || isFetching}
        onRefresh={() => refetch()}
        onEdit={(product) => setEditingProduct(product)}
        onDelete={handleDelete}
      />
    </div>
  );
}
