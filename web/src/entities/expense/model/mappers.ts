import { DesktopExpenseDto } from "@shared/api/desktop";
import { Expense } from "./types";

export function mapExpenseDto(dto: DesktopExpenseDto): Expense {
  return {
    id: dto.id,
    ownerId: dto.owner_id,
    productId: dto.product_id,
    ts: new Date(dto.ts),
    qty: dto.qty,
    unit: dto.unit,
    unitPrice: dto.unit_price,
    coef: dto.coef,
    total: dto.total,
    source: dto.source,
    updatedAt: new Date(dto.updated_at),
  };
}

