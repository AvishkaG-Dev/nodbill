import { z } from 'zod'

export const timeSchema = z.object({
  hours: z
    .string()
    .trim()
    .regex(/^\d{1,2}(\.\d{1,2})?$/, 'Enter hours such as 1.5.')
    .refine((value) => Number(value) > 0 && Number(value) <= 24, 'Enter hours between 0.01 and 24.'),
  date: z.string().min(1, 'Choose a date.'),
  note: z.string().trim().max(500, 'Use up to 500 characters.'),
})
export type TimeForm = z.infer<typeof timeSchema>
