import { z } from "zod";

export const priceUpdateSchema = z.object({
  new_price: z.number().positive("Price must be greater than zero"),
  new_coef: z.number().optional(),
  source: z.string().optional(),
});

export type PriceUpdateFormValues = z.infer<typeof priceUpdateSchema>;
