import { z } from 'zod'

// The API checks these again and has the last word.
export const quoteSchema = z.object({
  hours: z.string().trim().regex(/^\d{1,5}(\.\d{1,2})?$/, 'Enter hours such as 6 or 2.5.').refine((value) => Number(value) > 0 && Number(value) <= 10_000, 'Enter hours between 0.01 and 10,000.'),
  addedWorkingDays: z.string().trim().regex(/^\d{1,3}$/, 'Enter whole days, such as 1.').refine((value) => Number(value) <= 365, 'Use up to 365 days.'),
  included: z.string().trim().min(1, 'Write what the customer gets.').max(4000, 'Use up to 4,000 characters.'),
  notIncluded: z.string().trim().max(4000, 'Use up to 4,000 characters.'),
})

export type QuoteForm = z.infer<typeof quoteSchema>
