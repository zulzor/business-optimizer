export type PriceHistoryEntry = {
  id: number;
  productId: number;
  oldPrice: number | null;
  newPrice: number;
  oldCoef: number | null;
  newCoef: number;
  source: string;
  changedAt: Date;
};
