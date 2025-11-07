import { DesktopPriceHistoryDto } from "@shared/api/desktop";
import { PriceHistoryEntry } from "./types";

export function mapPriceHistoryDto(dto: DesktopPriceHistoryDto): PriceHistoryEntry {
  return {
    id: dto.id,
    productId: dto.product_id,
    oldPrice: dto.old_price,
    newPrice: dto.new_price,
    oldCoef: dto.old_coef,
    newCoef: dto.new_coef,
    source: dto.source,
    changedAt: new Date(dto.changed_at),
  };
}
