import { z } from "zod";

export const expenseFormSchema = z.object({
  product_id: z.number().int().positive("Выберите продукт"),
  ts: z.date().optional(),
  qty: z.number().positive("Количество должно быть больше нуля"),
  unit: z.string().optional(),
  unit_price: z.number().min(0, "Цена не может быть отрицательной").optional(),
  coef: z.number().min(0, "Коэффициент не может быть отрицательным").optional(),
  source: z.string().optional(),
});

export type ExpenseFormValues = z.infer<typeof expenseFormSchema>;

