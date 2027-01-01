import { z } from 'zod'

export const invoiceSchema = z.object({
  number: z.string().trim().min(1, 'Enter the invoice number.').max(50, 'Use up to 50 characters.'),
  date: z.string().min(1, 'Enter the invoice date.'),
})
export type InvoiceForm = z.infer<typeof invoiceSchema>
