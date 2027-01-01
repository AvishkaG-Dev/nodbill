/** The same work can be in more than one amount. Never add them together. */
export interface BillingTotals {
  currency: string
  approved: number
  done: number
  invoiced: number
  readyToInvoice: number
  readyCount: number
}

export interface InvoiceInput {
  number: string
  date: string
}

export const billingLists = ['ready', 'approved', 'done', 'invoiced'] as const
export type BillingList = (typeof billingLists)[number]
