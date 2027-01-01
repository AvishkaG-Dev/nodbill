import { queryOptions } from '@tanstack/react-query'
import { requestsKey } from '@/features/requests'
import { getDraft, getQuotes } from '../api/quotes.api'

// Under the requests key, because sending a quote also changes the request.
export const quotesQuery = (orgId: string, requestId: string) =>
  queryOptions({ queryKey: [...requestsKey(orgId), requestId, 'quotes'], queryFn: ({ signal }) => getQuotes(orgId, requestId, signal) })
export const draftQuery = (orgId: string, requestId: string) =>
  queryOptions({ queryKey: [...requestsKey(orgId), requestId, 'draft'], queryFn: ({ signal }) => getDraft(orgId, requestId, signal), staleTime: 0 })
