import { api } from '@/lib/api/client'
import { saveFile } from '@/lib/api/download'
import { changeNumber } from '@/lib/utils'
import type { Decision, DecisionInput, Quote, QuoteDraft, QuoteDraftInput } from '../types/quote.types'

const base = (orgId: string, requestId: string) => `/orgs/${orgId}/requests/${requestId}`

export const getQuotes = async (orgId: string, requestId: string, signal: AbortSignal) => (await api.get<Quote[]>(`${base(orgId, requestId)}/quotes`, { signal })).data
export const getDraft = async (orgId: string, requestId: string, signal: AbortSignal) => (await api.get<QuoteDraft>(`${base(orgId, requestId)}/quote-draft`, { signal })).data
export const saveDraft = (orgId: string, requestId: string, body: QuoteDraftInput) => api.put(`${base(orgId, requestId)}/quote-draft`, body)
/** Sends back what the preview showed. The API refuses when it is no longer true. */
export const sendQuote = (orgId: string, requestId: string, { revision, hourlyRate, currency }: QuoteDraft) =>
  api.post(`${base(orgId, requestId)}/quotes`, { revision, hourlyRate, currency })
export const decide = async (orgId: string, requestId: string, body: DecisionInput) => (await api.post<Decision>(`${base(orgId, requestId)}/decision`, body)).data
export const downloadReceipt = (orgId: string, requestId: string, number: number) => saveFile(`${base(orgId, requestId)}/receipt`, `${changeNumber(number)} receipt.pdf`)
