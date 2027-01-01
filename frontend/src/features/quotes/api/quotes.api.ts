import { api } from '@/lib/api/client'
import type { Quote, QuoteDraft, QuoteDraftInput } from '../types/quote.types'

const base = (orgId: string, requestId: string) => `/orgs/${orgId}/requests/${requestId}`

export const getQuotes = async (orgId: string, requestId: string, signal: AbortSignal) => (await api.get<Quote[]>(`${base(orgId, requestId)}/quotes`, { signal })).data
export const getDraft = async (orgId: string, requestId: string, signal: AbortSignal) => (await api.get<QuoteDraft>(`${base(orgId, requestId)}/quote-draft`, { signal })).data
export const saveDraft = (orgId: string, requestId: string, body: QuoteDraftInput) => api.put(`${base(orgId, requestId)}/quote-draft`, body)
/** Sends back what the preview showed. The API refuses when it is no longer true. */
export const sendQuote = (orgId: string, requestId: string, { revision, hourlyRate, currency }: QuoteDraft) =>
  api.post(`${base(orgId, requestId)}/quotes`, { revision, hourlyRate, currency })
