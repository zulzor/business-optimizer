import { z } from "zod";

export const productFormSchema = z.object({
  name: z.string().min(1, "Введите название"),
  unit: z.string().min(1, "Введите единицу измерения"),
  coef: z.number().positive("Коэффициент должен быть больше нуля"),
  base_price: z.number().min(0, "Цена не может быть отрицательной"),
  supplier: z.string().optional().or(z.literal("")),
  note: z.string().optional().or(z.literal("")),
});

export type ProductFormValues = z.infer<typeof productFormSchema>;
