import { DesktopProductDto } from "@shared/api/desktop";
import { Product } from "./types";

export function mapProductDto(dto: DesktopProductDto): Product {
  return {
    id: dto.id,
    ownerId: dto.owner_id,
    name: dto.name,
    unit: dto.unit,
    coef: Number(dto.coef),
    basePrice: Number(dto.base_price),
    supplier: dto.supplier ?? null,
    note: dto.note ?? null,
    updatedAt: new Date(dto.updated_at),
  };
}
