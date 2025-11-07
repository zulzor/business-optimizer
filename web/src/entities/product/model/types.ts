export type Product = {
  id: number;
  ownerId: number;
  name: string;
  unit: string;
  coef: number;
  basePrice: number;
  supplier?: string | null;
  note?: string | null;
  updatedAt: Date;
};
