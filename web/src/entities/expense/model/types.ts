export interface Expense {
  id: number;
  ownerId: number;
  productId: number;
  productName?: string;
  ts: Date;
  qty: number;
  unit: string;
  unitPrice: number;
  coef: number;
  total: number;
  source: string;
  updatedAt: Date;
}

