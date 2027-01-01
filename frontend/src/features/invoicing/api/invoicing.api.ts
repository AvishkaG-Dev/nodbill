import { api } from '@/lib/api/client'
import type { BillingTotals, InvoiceInput } from '../types/invoicing.types'

const invoice = (orgId: string, requestId: string) => `/orgs/${orgId}/requests/${requestId}/invoice`

export const getTotals = async (orgId: string, projectId: string | undefined, signal: AbortSignal) =>
  (await api.get<BillingTotals[]>(`/orgs/${orgId}/billing/totals`, { params: { projectId }, signal })).data
export const recordInvoice = (orgId: string, requestId: string, body: InvoiceInput) => api.put(invoice(orgId, requestId), body)
export const removeInvoice = (orgId: string, requestId: string) => api.delete(invoice(orgId, requestId))
