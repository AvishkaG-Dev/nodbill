import { queryOptions } from '@tanstack/react-query'
import { requestsKey } from '@/features/requests'
import { getTotals } from '../api/invoicing.api'

// Under the requests key, because every step of a request can change the totals.
export const totalsQuery = (orgId: string, projectId?: string) =>
  queryOptions({ queryKey: [...requestsKey(orgId), 'totals', projectId ?? 'all'], queryFn: ({ signal }) => getTotals(orgId, projectId, signal) })
